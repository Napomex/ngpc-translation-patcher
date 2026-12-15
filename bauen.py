"""NGPC-Patcher.exe bauen: alle fertigen BPS-Patches + Spielstand-Tabelle + patcher.cs.

    python bauen.py

Neue Spiele: Eintrag in SPEICHER ergänzen, dann neu bauen. Ohne Eintrag bricht der Bau ab.
Geprüft wird beim Bau: Patch ergibt die Ziel-CRC, Spielstand-Bereich ist in Quelle und Ziel leer (FF).
"""
import gzip
import struct
import subprocess
import sys
import zlib
from pathlib import Path

HIER = Path(__file__).resolve().parent
UE = HIER.parent
sys.path.insert(0, str(UE / '_tools'))
import nointro as NI  # noqa: E402
import patch as UP  # noqa: E402

CSC = r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
SPIELE = Path(r'X:\NGPC\Spiele')

# Original-CRC -> Liste (Bereich im Original, Bereich in der Übersetzung, Länge). Quelle: log.md der Spiele.
SPEICHER = {
    0x6DF986A3: [(0x1F0000, 0x1F0000, 0x10000)],  # Neo Poke-kun
    0x1F2872ED: [(0x78000, 0x78000, 0x4000)],     # Master of Syougi
    0xB51C3EBA: [(0x7A000, 0x7A000, 0x6000)],     # Koi Koi Mahjong (Lage nicht im Log belegt: freier Endbereich)
    0x0FD6F378: [(0x1F0000, 0x1F0000, 0x10000)],  # Cool Cool Jam
    0xA0334549: [(0x1F0000, 0x1F0000, 0x10000)],  # Densha de GO! 2
    0x77E37BAC: [(0x1F8000, 0x1F8000, 0x8000)],   # KOF Battle de Paradise
    0xF029F1C0: [(0x1E0000, 0x1E0000, 0x20000)],  # Unitron 2
    0x7A2D7635: [(0xFA000, 0x1FA000, 0x2000)],    # Bikkuriman 2000 (umgezogen)
    0x7F919DDE: [(0xF8000, 0x1F8000, 0x4000)],    # Memories Off Pure (umgezogen)
    0x4DA8A1C0: [(0xF8000, 0xF8000, 0x8000)],     # Party Mail
    0x3C010642: [(0x1F0000, 0x1F0000, 0x10000)],  # Rockman B&F
    0xEEEEFD6A: [(0x1B0000, 0x1B0000, 0x40000)],  # Ogre Battle Gaiden
    0xC2EE1EE5: [(0x1C0000, 0x1C0000, 0x20000)],  # Pocket Love If
    0x32DC2AA2: [(0xFA000, 0x1FA000, 0x2000)],    # Infinity Cure (umgezogen)
    0x78C21B5E: [(0x78000, 0x78000, 0x4000)],     # Dokodemo Mahjong
    0xC4E58FD2: [(0xFA000, 0x1FA000, 0x2000)],    # Melon-chan (umgezogen)
    0xCCBCFDA7: [(0x1F8000, 0x1F8000, 0x8000)],   # Card Fighters 2 Expand
    0xDDE08335: [(0x1C0000, 0x1C0000, 0x10000)],  # Youkai Shashinkan
    0xA9063D9E: [(0xF8000, 0x1F8000, 0x4000)],    # Nige-ron-pa (umgezogen)
    0x4760564A: [(0x1C0000, 0x1C0000, 0x10000),   # Neo Derby Champ: Puffer
                 (0x1E0000, 0x1E0000, 0x10000)],  # Neo Derby Champ: Spielstand
    0x05FA3EB0: [],                               # Hanafuda Doujou (Spielstände nur im RAM, log.md)
}

# Reihenfolge im Patcher; EN/DE/FR Pflicht, ES wo vorhanden.
SPRACHEN = ('en', 'de', 'fr', 'es')


def sprachen(o, dateien):
    assert {'en', 'de', 'fr'} <= set(dateien) <= set(SPRACHEN), '%s: Sprachen %s' % (o.name, sorted(dateien))
    return [sp for sp in SPRACHEN if sp in dateien]


def text(s):
    b = s.encode('utf-8')
    return struct.pack('<H', len(b)) + b


def leer(d, a, n):
    return d[a:a + n] == b'\xff' * n


def main():
    roms = {}
    for f in list(SPIELE.rglob('*.ngp')) + list(SPIELE.rglob('*.ngc')):
        if '_Archiv' in f.parts:
            continue
        d = f.read_bytes()
        roms.setdefault(zlib.crc32(d), d)
        s = NI.sauber(d)
        if s != d:
            roms.setdefault(zlib.crc32(s), s)
    for f in UE.glob('*/arbeit/original.ngc'):          # No-Intro-Kopien, die nicht in X:\NGPC\Spiele liegen
        d = f.read_bytes()
        roms.setdefault(zlib.crc32(d), d)

    kopf, blob, n = bytearray(), bytearray(), 0
    for o in sorted(p for p in UE.iterdir() if (p / 'patches').is_dir()):
        dateien = {b.stem.rsplit('_', 1)[1]: b for b in (o / 'patches').glob('*_??.bps')}
        if not dateien:
            continue
        liste = sprachen(o, dateien)
        q = int.from_bytes(dateien['en'].read_bytes()[-12:-8], 'little')
        assert q in SPEICHER, '%s: kein Eintrag in SPEICHER (%08X)' % (o.name, q)
        assert q in roms, '%s: Original fehlt (%08X)' % (o.name, q)
        src, bereiche = roms[q], SPEICHER[q]
        name = NI.NOINTRO[q].replace(' (Japan)', '')
        for a, _, m in bereiche:
            assert a + m <= len(src) and leer(src, a, m), '%s: Quellbereich %X nicht leer' % (o.name, a)
        kopf += text(name) + struct.pack('<IiB', q, len(src), len(bereiche))
        for a, z, m in bereiche:
            kopf += struct.pack('<iii', a, z, m)
        kopf += bytes((len(liste),))
        for sp in liste:
            p = dateien[sp].read_bytes()
            ziel = UP.bps_anwenden(src, p)
            for _, z, m in bereiche:
                assert z + m <= len(ziel) and leer(ziel, z, m), '%s %s: Zielbereich %X nicht leer' % (o.name, sp, z)
            g = gzip.compress(p, 9, mtime=0)
            kopf += sp.upper().encode() + struct.pack('<Iiii', zlib.crc32(ziel), len(ziel), len(blob), len(g))
            blob += g
        n += 1
        print('ok ', name)

    daten = HIER / 'daten'
    daten.mkdir(exist_ok=True)
    (daten / 'patches.bin').write_bytes(b'NGPT' + struct.pack('<i', n) + bytes(kopf) + bytes(blob))
    if not (daten / 'icon.ico').exists() or not (daten / 'logo.png').exists():
        import icon_bauen
        icon_bauen.main()
    exe = HIER / 'NGPC-Patcher.exe'
    r = subprocess.run([CSC, '/nologo', '/target:winexe', '/optimize+', '/codepage:65001', '/platform:anycpu',
                        '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll',
                        '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll',
                        '/win32icon:%s' % (daten / 'icon.ico'), '/resource:%s,icon.ico' % (daten / 'icon.ico'),
                        '/resource:%s,logo.png' % (daten / 'logo.png'),
                        '/resource:%s,patches.bin' % (daten / 'patches.bin'), '/out:%s' % exe,
                        str(HIER / 'patcher.cs'), str(HIER / 'oberflaeche.cs')],
                       capture_output=True, text=True, encoding='cp850', errors='replace')
    print(r.stdout, r.stderr)
    if r.returncode:
        sys.exit(r.returncode)
    print('%d Spiele, %.1f MB -> %s' % (n, exe.stat().st_size / 1048576, exe))


if __name__ == '__main__':
    main()
