"""Icon und Logo des NGPC-Patchers zeichnen: daten/icon.ico und daten/logo.png.

    python icon_bauen.py [VORSCHAU.png]

Drei Detailstufen, damit das Icon auch bei 16 Pixeln lesbar bleibt.
"""
import io
import struct
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

HIER = Path(__file__).resolve().parent
DATEN = HIER / 'daten'
S = 1024
OBEN, UNTEN = (255, 134, 90), (229, 64, 45)
TINTE, CREME = (27, 29, 38), (255, 244, 230)
LATEIN = r'C:\Windows\Fonts\segoeuib.ttf'
KANA = r'C:\Windows\Fonts\YuGothB.ttc'
GROESSEN = (16, 20, 24, 32, 40, 48, 64, 128, 256)


def p(*w):
    return [round(x * S) for x in w]


def mittig(d, cx, cy, text, schrift, farbe):
    a, b, c, e = d.textbbox((0, 0), text, font=schrift)
    d.text((cx - (a + c) / 2, cy - (b + e) / 2), text, font=schrift, fill=farbe)


def kachel():
    verlauf = Image.new('RGB', (1, S))
    for y in range(S):
        t = y / (S - 1)
        verlauf.putpixel((0, y), tuple(round(o + (u - o) * t) for o, u in zip(OBEN, UNTEN)))
    verlauf = verlauf.resize((S, S))
    maske = Image.new('L', (S, S), 0)
    ImageDraw.Draw(maske).rounded_rectangle(p(.03, .03, .97, .97), radius=round(.22 * S), fill=255)
    bild = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    bild.paste(verlauf, (0, 0), maske)
    return bild


def zeichnen(stufe):
    bild = kachel()
    d = ImageDraw.Draw(bild)
    if stufe == 0:   # 16 bis 24 Pixel: nur Bildschirm mit あ
        d.rounded_rectangle(p(.12, .12, .88, .88), radius=round(.12 * S), fill=TINTE)
        mittig(d, .5 * S, .5 * S, 'あ', ImageFont.truetype(KANA, round(.66 * S)), CREME)
        return bild
    d.rounded_rectangle(p(.10, .23, .90, .77), radius=round(.12 * S), fill=TINTE)
    d.rounded_rectangle(p(.29, .30, .71, .70), radius=round(.045 * S), fill=CREME)
    d.rectangle(p(.125, .475, .275, .525), fill=CREME)      # Steuerkreuz
    d.rectangle(p(.175, .425, .225, .575), fill=CREME)
    d.ellipse(p(.765, .455, .855, .545), fill=UNTEN)        # Knopf
    if stufe == 1:   # 32 bis 48 Pixel: nur あ
        mittig(d, .5 * S, .5 * S, 'あ', ImageFont.truetype(KANA, round(.32 * S)), TINTE)
        return bild
    mittig(d, .395 * S, .5 * S, 'あ', ImageFont.truetype(KANA, round(.155 * S)), TINTE)
    mittig(d, .615 * S, .5 * S, 'A', ImageFont.truetype(LATEIN, round(.20 * S)), UNTEN)
    d.line(p(.487, .465, .513, .5, .487, .535), fill=TINTE, width=round(.014 * S), joint='curve')
    return bild


def stufe_fuer(n):
    return 0 if n <= 24 else 1 if n <= 48 else 2


def dib(bild):
    n = bild.width
    roh = bild.convert('RGBA').transpose(Image.FLIP_TOP_BOTTOM).tobytes('raw', 'BGRA')
    zeile = ((n + 31) // 32) * 4
    return struct.pack('<IiiHHIIiiII', 40, n, n * 2, 1, 32, 0, len(roh) + zeile * n, 0, 0, 0, 0) + roh + bytes(zeile * n)


def ico(bilder):
    teile = []
    for b in bilder:
        if b.width >= 64:
            f = io.BytesIO()
            b.save(f, 'PNG', optimize=True)
            teile.append(f.getvalue())
        else:
            teile.append(dib(b))
    aus = struct.pack('<HHH', 0, 1, len(bilder))
    pos = 6 + 16 * len(bilder)
    for b, t in zip(bilder, teile):
        w = b.width if b.width < 256 else 0
        aus += struct.pack('<BBBBHHII', w, w, 0, 0, 1, 32, len(t), pos)
        pos += len(t)
    return aus + b''.join(teile)


def main():
    DATEN.mkdir(exist_ok=True)
    gross = {st: zeichnen(st) for st in (0, 1, 2)}
    bilder = [gross[stufe_fuer(n)].resize((n, n), Image.LANCZOS) for n in GROESSEN]
    (DATEN / 'icon.ico').write_bytes(ico(bilder))
    gross[2].resize((128, 128), Image.LANCZOS).save(DATEN / 'logo.png', optimize=True)
    print('icon.ico', (DATEN / 'icon.ico').stat().st_size, 'Byte')
    if len(sys.argv) > 1:
        blatt = Image.new('RGB', (1040, 620), (32, 34, 42))
        blatt.paste((238, 238, 238), (0, 310, 1040, 620))
        for zeile in (0, 310):
            x = 16
            for b in bilder:
                if b.width > 128:
                    continue
                f = max(1, 128 // b.width // 2)
                g = b.resize((b.width * f, b.height * f), Image.NEAREST)
                blatt.paste(g, (x, zeile + 20), g)
                blatt.paste(b, (x, zeile + 170), b)
                x += g.width + 14
            g = bilder[-1]
            blatt.paste(g.resize((200, 200), Image.LANCZOS), (820, zeile + 40), g.resize((200, 200), Image.LANCZOS))
        blatt.save(sys.argv[1])


if __name__ == '__main__':
    main()
