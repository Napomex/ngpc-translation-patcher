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
IN_ARBEIT = set()  # Ordner mit Patches, die noch nicht fertig sind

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
    0x77CAA548: [(0x1D0000, 0x1D0000, 0x10000)],  # Dark Arms (englisches Original, nur DE/FR/ES)
    0xD29EC1BA: [(0x1E0000, 0x1E0000, 0x10000)],  # Metal Slug 1st Mission (englisches Original)
    0x18E692A5: [(0x1FA000, 0x1FA000, 0x2000)],   # Metal Slug 2nd Mission (8-KB-Block, Kennung 2TEM)
    0x1273B10E: [(0x0FA000, 0x0FA000, 0x2000)],   # Delta Warp (1 MB No-Intro, EN über BIOS, nur DE/FR/ES)
    0xF1716FDF: [(0x1E0000, 0x1E0000, 0x10000)],  # Big Bang Pro Wrestling (EN über BIOS, nur DE/FR/ES)
    0x3807DF4F: [(0x0FA000, 0x1FA000, 0x2000)],   # Biomotor Unitron (1 -> 2 MB, Spielstand wandert nach 0x1FA000, Kopf im Original)
    0xE705E30E: [(0x1E0000, 0x1E0000, 0x10000)],  # Faselei! (Kennung FAS1)
    0x4238A840: [(0x1F0000, 0x1F0000, 0x8000)],   # The Last Blade (Spielstand LAST BLADE 2.00)
    0xB02C2BE7: [(0x1F8000, 0x1F8000, 0x4000)],   # SNK Gals' Fighters (Startsatz SNKGF-V1.00 im No-Intro)
    0x9BC63F27: [(0x1F8000, 0x1F8000, 0x4000)],   # King of Fighters R-2 (Spielstand 0x1F8000/0x1FA000 je 0x100)
    0x58A62FB2: [(0x1F0000, 0x1F0000, 0x8000)],   # Samurai Shodown! 2 (Kopf SAMPLE SAVE PRG)
    0x32E4696A: [],                               # Samurai Shodown! (NGP, schreibt nie in den Flash, log.md)
    0xE7E5D6E8: [(0x1FA000, 0x1FA000, 0x2000)],   # Fatal Fury First Contact (Satz 0x100 bei 0x1FA000)
    0xDCEB7E11: [(0x1F8000, 0x1F8000, 0x4000)],   # King of Fighters R-1 (NGP, 0x1F8000/0x1FA000 je 0x100)
    0x8D0610AC: [(0x60000, 0x60000, 0x300), (0x70000, 0x70000, 0x300)],  # Puzzle Link (Spielstand je 0x300)
    0xBA9CA21C: [(0xF8000, 0xF8000, 0x4000)],    # Puzzle Link 2 (0x2F8000-0x2FA3FF)
    0x682A7A7B: [(0x1F8000, 0x1F8000, 0x4000)],   # Match of the Millennium (4 MB, 0x1F8000/0x1FA000 je 0x100)
    0x1BF412F5: [(0x0FA000, 0x1FA000, 0x2000)],   # Cotton (1 -> 2 MB, Spielstand Block 17 -> 33, 0xFA000 -> 0x1FA000)
    0x8BD22145: [(0x1F8000, 0x1F8000, 0x4000)],   # Sonic Pocket Adventure (0x1F8000/0x1FA000 je 0xC00)
    0x5EA9559E: [(0x0FA000, 0x0FA000, 0x2000)],   # Puyo Pop (Spielstand Block 0xFA000-0xFBFFF)
    0x7712F82D: [(0x0F0000, 0x0F0000, 0x8000)],   # Magical Drop Pocket (Spielstand 0xF0000-0xF00FF, Block 0xF0000-0xF7FFF)
    0x83DB5772: [(0x1E0000, 0x1E0000, 0x10000)],  # Dive Alert Becky's Version (beschrieben 0x1E0000-0x1E0EFF)
    0xB073D601: [(0x60000, 0x60000, 0x10000), (0x70000, 0x70000, 0x10000)],  # Bust-A-Move Pocket (1 -> 2 MB, beschrieben je 0xE00)
    0xE0E853DD: [(0x1E0000, 0x1E0000, 0x10000)],  # Neo Turf Masters (Kennung SAURUS GOLF 00C, reihum in 0x400-Schritten)
    0x21E8CC15: [],  # Pac-Man (schreibt nie in den Flash, log.md)
    0xE0B9AA22: [(0x7A000, 0x7A000, 0x2000)],  # Pocket Tennis Color, Block 8 KB
    0xF20FF9F2: [(0xF8000, 0xF8000, 0x4000)],  # Crush Roller, zwei Bloecke zu 8 KB
    0x94B63A97: [(0x1F8000, 0x1F8000, 0x4000)],  # Card Fighters' Clash, zwei Bloecke zu 8 KB
    0x80CE137B: [(0x1F8000, 0x1F8000, 0x4000)],  # Card Fighters' Clash, zwei Bloecke zu 8 KB
    0x2ED72635: [(0xF8000, 0xF8000, 0x2000)],  # Cool Boarders Pocket, Block 8 KB
    0x6FEFA4B8: [(0xE0000, 0xE0000, 0x1C000)],  # Neo Baccarat (nicht in No-Intro), Spielstand E0000, E1000, F0000, F8000
    0x67E6DC56: [(0x70000, 0x70000, 0x90000)],  # Picture Puzzle: ab 0x70000 Spielstand (70000, 80000) und Rauschen, so passt auch die 512-KB-Fassung
    0x90732D53: [],  # Shanghai Mini, kein Spielstand im Flash (nur RAM)
    0x5D028C99: [(0xF0000, 0xF0000, 0x8000)],  # Neo Dragon's Wild v13, Block 32 KB
    0xE79DC5B3: [(0xF8000, 0xF8000, 0x4000)],  # Neo Mystery Bonus, Spielstand 0xF8000 und Kopie 0xFA000
    0x7F1779CD: [(0xF8000, 0xF8000, 0x4000)],  # Dynamite Slugger, Spielstand 0xF8000 und 0xFA000
    0xD1434DF5: [(0xF0000, 0xF0000, 0xC000)],  # Baseball Stars Color und SW: schreibt ab 0xF8000, Bestand hat auch 256 Byte bei 0xF0000
    0xCAA3A827: [(0xF0000, 0xF0000, 0xC000)],  # Baseball Stars Color und SW: schreibt ab 0xF8000, Bestand hat auch 256 Byte bei 0xF0000
    0xBE47E531: [(0x1F0000, 0x1F0000, 0x8000)],  # Evolution, Spielstand 0x1F0000
    0x2F6EB991: [(0xF8000, 0xF8000, 0x4000)],  # Neo Cherry Master Color und SW, Spielstand 0xF8000 bis 0xFA0FF
    0xD5B4696C: [(0xF8000, 0xF8000, 0x4000)],  # Neo Cherry Master Color und SW, Spielstand 0xF8000 bis 0xFA0FF
    0xEF75081B: [(0x1E0000, 0x1E0000, 0x10000)],  # Dive Alert Matt's Version (gleicher Bau, 3 Byte anders)
}

# Reihenfolge im Patcher; EN/DE/FR Pflicht, ES wo vorhanden.
SPRACHEN = ('en', 'de', 'fr', 'es')


def sprachen(o, dateien):
    # Japanische Originale: EN/DE/FR Pflicht, ES optional. Englische Originale (kein en-Patch): DE/FR/ES Pflicht.
    pflicht = {'en', 'de', 'fr'} if 'en' in dateien else {'de', 'fr', 'es'}
    assert pflicht <= set(dateien) <= set(SPRACHEN), '%s: Sprachen %s' % (o.name, sorted(dateien))
    return [sp for sp in SPRACHEN if sp in dateien]


def gruppen():
    # Je Spiel (Ordner, {Sprache: BPS}). Ein Ordner kann mehrere Fassungen enthalten (Dive Alert: becky und matt).
    for o in sorted(p for p in UE.iterdir() if (p / 'patches').is_dir() and p.name not in IN_ARBEIT):
        g = {}
        for b in sorted((o / 'patches').glob('*_??.bps')):
            stamm, sp = b.stem.rsplit('_', 1)
            g.setdefault(stamm, {})[sp] = b
        for stamm in sorted(g):
            yield o, g[stamm]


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
    for o, dateien in gruppen():
        liste = sprachen(o, dateien)
        q = int.from_bytes(dateien[liste[0]].read_bytes()[-12:-8], 'little')
        assert q in SPEICHER, '%s: kein Eintrag in SPEICHER (%08X)' % (o.name, q)
        assert q in roms, '%s: Original fehlt (%08X)' % (o.name, q)
        src, bereiche = roms[q], SPEICHER[q]
        name = NI.NOINTRO[q].replace(' (Japan)', '').replace(' (USA)', '')
        # Vorgabe: Inhalt des Bereichs im sauberen Original (meist leer; Biomotor Unitron hat einen Spielstandkopf)
        vorgabe = {a: src[a:a + m].rstrip(b'\xff') for a, _, m in bereiche}
        for a, _, m in bereiche:
            assert a + m <= len(src), '%s: Quellbereich %X zu groß' % (o.name, a)
        kopf += text(name) + struct.pack('<IiB', q, len(src), len(bereiche))
        for a, z, m in bereiche:
            kopf += struct.pack('<iiii', a, z, m, len(vorgabe[a])) + vorgabe[a]
        kopf += bytes((len(liste),))
        for sp in liste:
            p = dateien[sp].read_bytes()
            ziel = UP.bps_anwenden(src, p)
            for _, z, m in bereiche:
                assert z + m <= len(ziel) and ziel[z:z + m] == (vorgabe[a] + b'\xff' * m)[:m], '%s %s: Zielbereich %X nicht leer' % (o.name, sp, z)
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
