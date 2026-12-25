# NGPC Translation Patcher

![NGPC Translation Patcher](daten/logo.png)

A small Windows tool that turns your own Neo Geo Pocket (Color) ROM into a fan translation: 21 Japan-only games into **English, German, French or Spanish** and 42 games that were already in English into **German, French or Spanish**.

**Download:** [NGPC-Patcher.exe](https://160x152.com/patcher/download)

## How to use

1. Start `NGPC-Patcher.exe`. It needs .NET Framework 4, which is already part of Windows 10 and 11.
2. Drop your ROM (`.ngc`, `.ngp`, `.npc` or `.zip`) into the window, or click to browse.
3. Pick English, Deutsch, Français or Español. Games that already are in English only offer the other three.
4. Choose whether to keep the save data stored in the ROM file.
5. Click **Create translated ROM**. Your original file is never changed.

No ROMs are included. You need your own copy of the game. The tool recognizes the dumps listed below, also when save data is stored in the file.

Windows SmartScreen may warn you because the EXE is not signed. Click **More info**, then **Run anyway**.

## Supported games

### Japan-only games (EN, DE, FR, ES)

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

### English originals (DE, FR, ES)

| Game | No-Intro CRC32 |
|---|---|
| Baseball Stars | CAA3A827 |
| Baseball Stars Color | D1434DF5 |
| Big Bang Pro Wrestling | F1716FDF |
| Biomotor Unitron | 3807DF4F |
| Bust-A-Move Pocket | B073D601 |
| Cool Boarders Pocket | 2ED72635 |
| Cotton: Fantastic Night Dreams | 1BF412F5 |
| Crush Roller | F20FF9F2 |
| Dark Arms: Beast Buster 1999 | 77CAA548 |
| Delta Warp | 1273B10E |
| Dive Alert: Becky's Version | 83DB5772 |
| Dive Alert: Matt's Version | EF75081B |
| Dynamite Slugger | 7F1779CD |
| Evolution: Eternal Dungeons | BE47E531 |
| Faselei! | E705E30E |
| Fatal Fury: First Contact | E7E5D6E8 |
| King of Fighters R-1 | DCEB7E11 |
| King of Fighters R-2 | 9BC63F27 |
| The Last Blade: Beyond the Destiny | 4238A840 |
| Magical Drop Pocket | 7712F82D |
| Metal Slug: 1st Mission | D29EC1BA |
| Metal Slug: 2nd Mission | 18E692A5 |
| Neo Baccarat | 6FEFA4B8 (V1.6, not in No-Intro) |
| Neo Cherry Master | D5B4696C |
| Neo Cherry Master Color | 2F6EB991 |
| Neo Dragon's Wild | 5D028C99 |
| Neo Mystery Bonus | E79DC5B3 |
| Neo Turf Masters | E0E853DD |
| Pac-Man | 21E8CC15 |
| Picture Puzzle | 67E6DC56 (1 MB dump, not in No-Intro) |
| Pocket Tennis Color | E0B9AA22 |
| Puyo Pop | 5EA9559E |
| Puzzle Link | 8D0610AC |
| Puzzle Link 2 | BA9CA21C |
| Samurai Shodown! | 32E4696A |
| Samurai Shodown! 2 | 58A62FB2 |
| Shanghai Mini | 90732D53 |
| SNK Gals' Fighters | B02C2BE7 |
| SNK vs. Capcom: Card Fighters' Clash, Capcom Version | 80CE137B |
| SNK vs. Capcom: Card Fighters' Clash, SNK Version | 94B63A97 |
| SNK vs. Capcom: The Match of the Millennium | 682A7A7B |
| Sonic the Hedgehog Pocket Adventure | 8BD22145 |

## Translation notes

Wordplay, names, dialect and other passages that are hard to carry over from Japanese are explained for the 21 Japan-only games in [notes](notes/README.md), with the English, German and French solutions. The Spanish solutions are not in these notes yet.

## Found a mistake? Please report it

These translations were made with the help of AI and checked in emulators. Mistakes are still possible, and every report makes them better.

[Open a translation report](https://github.com/Napomex/ngpc-translation-patcher/issues/new?template=translation_error.yml) and **always add a screenshot or photo** of the screen. Without a picture it is very hard to find the exact text.

## Why some games were translated again

A few of the Japan-only games already had fan translations, in English only and some of them unfinished. Thanks to everyone who worked on them! They were translated again so that all games are in one place, in four languages, with the same quality checks, and can be improved and maintained together.

## Known limitations

- Tested in emulators. Most games have not been tested on real hardware yet.
- Neo Dragon's Wild and Neo Cherry Master (both versions): the originals do not run in our test emulator, so only adapted test copies were played. Reports from real hardware are especially welcome.
- Evolution: Eternal Dungeons: the later part of the story was checked scene by scene, but not played through in one go.
- Link cable modes are mostly untested.
- A few lines stay in Japanese on purpose: in Memories Off: Pure, Infinity Cure and Pocket Love if, lines that describe minors in a sensual way. In Densha de Go! 2 the katakana vehicle codes in the name wheel.
- Names stored in a Japanese save may look wrong after translation.

## Building

The EXE embeds the BPS patches of all games. `bauen.py` collects them from the local translation workspace and compiles `patcher.cs` and `oberflaeche.cs` with the C# compiler of .NET Framework 4. `icon_bauen.py` draws the icon, and `pruefen.py` tests the finished EXE against all games through its hidden command line mode (`--cli ROM EN|DE|FR|ES behalten|leeren TARGET`). The build scripts expect that workspace and the original ROMs, which are not part of this repository.

## License

[CC BY-NC-SA 4.0](LICENSE): you may share and improve this project, but not sell it or use it commercially. Modified versions must use the same license and keep the credit line **"NGPC Translation Patcher by Napomex (https://160x152.com)"**, and say what was changed. The license covers the code, patches, notes and artwork of this project, not the original games.

## Credits

Fan translation by Napomex and Claude. Mizuki Shigeru no Youkai Shashinkan: text revision by rbrnr, see also the [fan site](https://160x152.com/youkai/). [160x152.com](http://160x152.com)

Not affiliated with SNK or the original publishers. All game names are trademarks of their owners.
