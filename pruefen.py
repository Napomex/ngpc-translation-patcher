"""NGPC-Patcher.exe gegen alle Spiele prüfen (über die Kommandozeile der echten EXE).

    python pruefen.py ARBEITSORDNER

Prüft je Spiel und Sprache: saubere ROM, ROM mit künstlichem Spielstand (behalten und leeren), dazu ZIP,
echte Spielstände aus dem Bestand, unbekannte ROM, schon übersetzte ROM, Schutz des Originals.
Die Testdateien landen in ARBEITSORDNER und werden danach gelöscht.
"""
import random
import shutil
import subprocess
import sys
import zipfile
import zlib
from pathlib import Path

HIER = Path(__file__).resolve().parent
sys.path.insert(0, str(HIER))
sys.path.insert(0, str(HIER.parent / '_tools'))
import bauen as B  # noqa: E402
import nointro as NI  # noqa: E402
import patch as UP  # noqa: E402

EXE = str(HIER / 'NGPC-Patcher.exe')
fehler = []


def lauf(rom, sp, art, ziel):
    r = subprocess.run([EXE, '--cli', str(rom), sp, art, str(ziel)], capture_output=True, text=True,
                       encoding='utf-8', errors='replace')
    return r.returncode, r.stdout.strip()


def pruef(ok, text):
    if not ok:
        fehler.append(text)
        print('FEHLER', text)


def main():
    t = Path(sys.argv[1]) / 'patcher_test'
    shutil.rmtree(t, ignore_errors=True)
    t.mkdir(parents=True)
    roms, echt = {}, {}
    for f in list(B.SPIELE.rglob('*.ngp')) + list(B.SPIELE.rglob('*.ngc')):
        if '_Archiv' in f.parts:
            continue
        d = f.read_bytes()
        roms.setdefault(zlib.crc32(d), d)
        s = NI.sauber(d)
        if s != d:
            roms.setdefault(zlib.crc32(s), s)
            echt[zlib.crc32(s)] = d
    for f in B.UE.glob('*/arbeit/original.ngc'):
        d = f.read_bytes()
        roms.setdefault(zlib.crc32(d), d)
    zufall = random.Random(1)
    faelle = spiele = 0
    try:
        for o, dateien in B.gruppen():
            spiele += 1
            liste = B.sprachen(o, dateien)
            erste = liste[0]
            q = int.from_bytes(dateien[erste].read_bytes()[-12:-8], 'little')
            src, bereiche = roms[q], B.SPEICHER[q]
            sauber = t / 'sauber.ngc'
            sauber.write_bytes(src)
            mit = bytearray(src)
            for a, _, m in bereiche:
                mit[a:a + m] = zufall.randbytes(m)
            (t / 'mit.ngc').write_bytes(mit)
            for sp in B.sprachen(o, dateien):
                soll = UP.bps_anwenden(src, dateien[sp].read_bytes())
                aus = t / 'aus.ngc'
                c, m = lauf(sauber, sp.upper(), 'behalten', aus)
                pruef(c == 0 and 'spielstand=False' in m and aus.read_bytes() == soll, '%s %s sauber: %s' % (o.name, sp, m))
                c, m = lauf(t / 'mit.ngc', sp.upper(), 'leeren', aus)
                pruef(c == 0 and ('spielstand=%s' % bool(bereiche)) in m and aus.read_bytes() == soll, '%s %s leeren: %s' % (o.name, sp, m))
                erwartet = bytearray(soll)
                for a, z, n in bereiche:
                    erwartet[z:z + n] = mit[a:a + n]
                c, m = lauf(t / 'mit.ngc', sp.upper(), 'behalten', aus)
                pruef(c == 0 and aus.read_bytes() == bytes(erwartet), '%s %s behalten: %s' % (o.name, sp, m))
                faelle += 3
            with zipfile.ZipFile(t / 'rom.zip', 'w', zipfile.ZIP_DEFLATED) as z:
                z.writestr('spiel.ngc', bytes(mit))
            c, m = lauf(t / 'rom.zip', 'DE', 'behalten', t / 'aus.ngc')
            pruef(c == 0 and ('spielstand=%s' % bool(bereiche)) in m, '%s ZIP: %s' % (o.name, m))
            faelle += 1
            if q in echt:
                (t / 'echt.ngc').write_bytes(echt[q])
                soll = bytearray(UP.bps_anwenden(src, dateien['de'].read_bytes()))
                e = echt[q] + b'\xff' * max(0, len(src) - len(echt[q]))  # gekürzte Dumps auffüllen
                for a, z, n in bereiche:
                    soll[z:z + n] = e[a:a + n]
                c, m = lauf(t / 'echt.ngc', 'DE', 'behalten', t / 'aus.ngc')
                hat = any(e[a:a + n] != src[a:a + n] for a, z, n in bereiche)
                pruef(c == 0 and ('spielstand=%s' % hat) in m and (t / 'aus.ngc').read_bytes() == bytes(soll), '%s echter Spielstand: %s' % (o.name, m))
                print('   echter Spielstand ok:', o.name)
                faelle += 1
            kaputt = bytearray(src)
            kaputt[0x1000] ^= 0xFF
            (t / 'kaputt.ngc').write_bytes(kaputt)
            c, _ = lauf(t / 'kaputt.ngc', erste.upper(), 'leeren', t / 'nie.ngc')
            pruef(c == 2 and not (t / 'nie.ngc').exists(), '%s veränderte ROM nicht abgelehnt' % o.name)
            (t / 'fertig.ngc').write_bytes(UP.bps_anwenden(src, dateien[erste].read_bytes()))
            c, m = lauf(t / 'fertig.ngc', 'DE', 'leeren', t / 'nie.ngc')
            pruef(c == 2 and 'already' in m, '%s schon übersetzt: %s' % (o.name, m))
            vorher = sauber.read_bytes()
            c, _ = lauf(sauber, erste.upper(), 'leeren', sauber)
            pruef(c == 1 and sauber.read_bytes() == vorher, '%s Original überschrieben' % o.name)
            faelle += 3
            print('ok ', o.name)
    finally:
        shutil.rmtree(t, ignore_errors=True)
    print('%d Spiele, %d Fälle, %d Fehler' % (spiele, faelle, len(fehler)))
    sys.exit(1 if fehler else 0)


if __name__ == '__main__':
    main()
