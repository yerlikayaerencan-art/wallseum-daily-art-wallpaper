# Wallseum: Daily Art Wallpaper for Mac and Windows

[Türkçe](README.tr.md)

**A small museum on your desktop: famous paintings as wallpaper, each with its story.**

Most wallpapers are just something behind your windows. Wallseum hangs a real work of art there and tells you why it matters. Pick from 77 works, from ancient Greek pottery and İznik tiles to Vermeer, Hokusai, Van Gogh and Mondrian. Read the short story behind one, put it on your wall, or let a new one arrive every day.

**[Download for Mac or Windows](https://github.com/yerlikayaerencan-art/wallseum-daily-art-wallpaper/releases/latest)**

![Madame X in the Wallseum window](docs/explore.png)

## What it does

- **Sets the wallpaper properly.** The whole work is shown, never cropped. The space around it is filled with colours taken from the edges of the picture, at the resolution of each display.
- **Changes daily, if you like.** The next work arrives once a day, even if the computer was asleep when it was due.
- **Tells the story.** Every work has a short description in English, French and Turkish.
- **Shows its sources.** Each description lists the museum pages and articles it is based on, with links.
- **Dresses for the period.** Colours, typefaces and ornaments change with the art: waves for Edo Japan, rays for Art Deco, curtains for the Baroque.
- **Prepares a lock screen picture** with the title, artist and date written on it.
- **Stays out of the way.** It works offline, needs no account and sits in the menu bar or system tray.

![Description and sources of a Botticelli painting](docs/sources.png)

## Mac

Needs Apple silicon and macOS 15 or later.

1. Download `Wallseum-Mac.zip` from the [latest release](https://github.com/yerlikayaerencan-art/wallseum-daily-art-wallpaper/releases/latest) and open it.
2. Move **Wallseum.app** to Applications.
3. The app is not signed with an Apple developer certificate, so macOS blocks it the first time. Open it once, then go to **System Settings → Privacy & Security** and choose **Open Anyway**.
4. Look for the picture frame in the menu bar.

To build it yourself, install Apple's command line tools (`xcode-select --install`) and run `./build.sh`. The app appears in `build`.

## Windows

For Windows 10 (1903 or later) and Windows 11. Nothing else to install.

1. Download `Wallseum-Windows.zip` from the [latest release](https://github.com/yerlikayaerencan-art/wallseum-daily-art-wallpaper/releases/latest), right-click it and choose **Extract All**.
2. Open **Wallseum.exe**. Keep the `Veri` folder next to it: the art is in there.
3. The app is not signed, so Windows may show a warning. Choose **More info → Run anyway**.
4. Look for the icon near the clock, or behind the **^** arrow.

To build it yourself, install the .NET 10 SDK and run `dotnet build windows/Wallseum.csproj -c Release -o out`.

The Windows version is new. Every change is built and checked automatically on a real Windows machine, but setups with several displays have not been tried yet. If something looks wrong, please open an issue with a screenshot.

## Images and texts

The pictures come from the open access collections of The Metropolitan Museum of Art and The Cleveland Museum of Art, and from Wikimedia Commons, where they are marked as public domain or CC0. The descriptions were written for this project. [KAYNAKLAR.md](KAYNAKLAR.md) lists the origin of every image and the sources of every text.

## Licence

The source is open to read, use, change and share for any noncommercial purpose, under the [PolyForm Noncommercial License 1.0.0](LICENSE.md). Selling it or using it commercially is not allowed. Because of that limit, this is *source-available* software rather than open source in the strict sense.

The licence covers the code and does not restrict the public domain artworks.
