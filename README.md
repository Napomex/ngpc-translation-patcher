# NGPC Translation Patcher

![NGPC Translation Patcher](daten/logo.png)

A small Windows tool that turns your own Japanese Neo Geo Pocket Color ROM into an **English, German, French or Spanish** fan translation.

**Download:** [NGPC-Patcher.exe](https://160x152.com/patcher/download)

## How to use

1. Start `NGPC-Patcher.exe`. It needs .NET Framework 4, which is already part of Windows 10 and 11.
2. Drop your ROM (`.ngc`, `.ngp`, `.npc` or `.zip`) into the window, or click to browse.
3. Pick English, Deutsch, Français or Español. Spanish is available for every game except Mizuki Shigeru no Youkai Shashinkan (coming later).
4. Choose whether to keep the save data stored in the ROM file.
5. Click **Create translated ROM**. Your original file is never changed.

No ROMs are included. You need the Japanese release of the game. The tool recognizes the No-Intro dumps listed below, also when save data is stored in the file.

Windows SmartScreen may warn you because the EXE is not signed. Click **More info**, then **Run anyway**.

## Supported games

| Game | No-Intro CRC32 |
|---|---|
| Bikkuriman 2000: Viva! Pocket Festival! | 7A2D7635 |
| Cool Cool Jam | 0FD6F378 |
| Densetsu no Ogre Battle Gaiden: Zenobia no Ouji | EEEEFD6A |
| Densha de Go! 2 on NeoGeo Pocket | A0334549 |
| Dokodemo Mahjong | 78C21B5E |
| Ganbare Neo Poke-kun | 6DF986A3 |
| Infinity Cure | 32DC2AA2 |
| Kikou Seiki Unitron (Biomotor Unitron 2) | F029F1C0 |
| The King of Fighters: Battle de Paradise | 77E37BAC |
| Koi Koi Mahjong | B51C3EBA |
| Melon-chan no Seichou Nikki | C4E58FD2 |
| Memories Off: Pure | 7F919DDE |
| Mizuki Shigeru no Youkai Shashinkan | DDE08335 |
| Neo Derby Champ Daiyosou | 4760564A |
| Nige-ron-pa | A9063D9E |
| Party Mail | 4DA8A1C0 |
| Pocket Love if | C2EE1EE5 |
| Rockman: Battle & Fighters (Mega Man) | 3C010642 |
| Shougi no Tatsujin Color (Master of Syougi) | 1F2872ED |
| SNK vs. Capcom: Card Fighters 2 Expand Edition | CCBCFDA7 |
| Soreike!! Hanafuda Doujou | 05FA3EB0 |

## Translation notes

Wordplay, names, dialect and other passages that are hard to carry over from Japanese are explained for every game in [notes](notes/README.md), with the English, German and French solutions. The Spanish solutions are not in these notes yet.

## Found a mistake? Please report it

These translations were made with the help of AI and checked in emulators. Mistakes are still possible, and every report makes them better.

[Open a translation report](https://github.com/Napomex/ngpc-translation-patcher/issues/new?template=translation_error.yml) and **always add a screenshot or photo** of the screen. Without a picture it is very hard to find the exact text.

## Why some games were translated again

A few of these games already had fan translations, in English only and some of them unfinished. Thanks to everyone who worked on them! They were translated again so that all games are in one place, in four languages, with the same quality checks, and can be improved and maintained together.

## Known limitations

- Tested in emulators. Tests on real hardware are still pending.
- A few lines stay in Japanese on purpose: in Memories Off: Pure, Infinity Cure and Pocket Love if, lines that describe minors in a sensual way. In Densha de Go! 2 the katakana vehicle codes in the name wheel.
- Names stored in a Japanese save may look wrong after translation.

## Building

The EXE embeds the BPS patches of all games. `bauen.py` collects them from the local translation workspace and compiles `patcher.cs` and `oberflaeche.cs` with the C# compiler of .NET Framework 4. `icon_bauen.py` draws the icon, and `pruefen.py` tests the finished EXE against all games through its hidden command line mode (`--cli ROM EN|DE|FR behalten|leeren TARGET`). The build scripts expect that workspace and the original ROMs, which are not part of this repository.

## License

[CC BY-NC-SA 4.0](LICENSE): you may share and improve this project, but not sell it or use it commercially. Modified versions must use the same license and keep the credit line **"NGPC Translation Patcher by Napomex (https://160x152.com)"**, and say what was changed. The license covers the code, patches, notes and artwork of this project, not the original games.

## Credits

Fan translation by Napomex and Claude. [160x152.com](http://160x152.com)

Not affiliated with SNK or the original publishers. All game names are trademarks of their owners.
