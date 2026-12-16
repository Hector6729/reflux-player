# Reflux Player

An **unofficial** player for *Drunken Goddess Reflux* on **Mac** and **Android**.

Reflux Player contains nothing from the game: no pictures, sounds, models, films, text or data.
It plays **your own copy**. You turn your copy into a data pack with **Reflux Importer** (in this repository),
and Reflux Player reads that pack. Your game folder is only read, never changed, and nothing is sent anywhere.

## What you need
- Your own installed copy of *Drunken Goddess Reflux* (the Windows version; copy its folder to your Mac if that's where you import).
- A Mac with Apple silicon, or an Android phone or tablet (64-bit, Android 10 or later).
- A computer to run the importer once (macOS or Windows) with the [.NET 10 runtime](https://dotnet.microsoft.com/download/dotnet/10.0).
- For Android also: [Android platform tools](https://developer.android.com/tools/releases/platform-tools) (`adb`), USB debugging on
  the phone, and Intel's ISPC Texture Compressor library (see [Building the importer](#building-the-importer)).

## Getting started
1. Download from the [Releases](../../releases) page:
   - `RefluxPlayer-<version>-mac.zip` (Mac) and/or `RefluxPlayer-<version>-android.apk` (Android: one file, install it like any APK)
   - `RefluxImporter-<version>.zip` (the importer, for Mac or Windows)
2. Unzip the importer and run it:
   - **Mac:** double-click `RefluxImporter.command` and drag your game folder into the window when it asks. The pack goes to
     `~/Library/Application Support/Reflux Player/Pack`, where the Mac app finds it.
   - **Windows:** double-click `RefluxImporter.bat` (for a phone, run `RefluxImporter.bat --phone` from a command prompt or `./RefluxImporter.bat --phone` if the other gives an error).
   - **Phone or tablet:** run it with `--phone`, with the device connected by USB and USB debugging on. The importer makes the
     pack and copies it onto the device with `adb`. Without `adb`, it prints the command to copy it yourself.
3. Start Reflux Player. Without a pack it shows how to import; press **Check again** when you're done.

Importing takes about a minute on a Mac (a phone pack takes about two, because films are made smaller for phones). The pack
is about 1.7 GB (Mac) or 1.3 GB (phone).

The Mac app and the importer are not signed by Apple, so macOS stops each one the first time: open it once, then go to
**System Settings → Privacy & Security** and click **Open Anyway**.

## Checking your download
Each release lists the SHA-256 checksum of every file, in its notes and in `SHA256SUMS.txt`. Check a file with
`shasum -a 256 <file>` (Mac) or `certutil -hashfile <file> SHA256` (Windows).

## Updates
Reflux Player and the importer check this repository's latest release when they start and show a link if there is a newer
one. Nothing is downloaded by itself. When an update needs a new pack, the app says so: run the new importer again.

## Options of the importer
```
RefluxImporter [--game <folder>] [--phone] [--out <folder>] [--no-copy] [--no-update-check]
```

## What's in this repository
- `Importer/`: the source of Reflux Importer (C#, .NET 10). It contains no game content: it reads your copy at import time.
- `tools/release_importer.sh`: builds the importer's release zip.

The Reflux Player app itself is published as ready-made builds on the Releases page.

## Building the importer
```
cd Importer
dotnet build -c Release
dotnet bin/Release/net10.0/RefluxImporter.dll --game <your game folder>
```
A phone pack needs Intel's ISPC Texture Compressor library (`libispc_texcomp.dylib` on Mac, `ispc_texcomp.dll` on Windows;
MIT licence) next to the program, or its path in `ISPC_TEXCOMP`. A Mac pack works without it: about 150 of its pictures are
then stored uncompressed (the pack grows from 1.7 to 1.9 GB).

## Dev Implementations

The macOS build provides a test / mod menu, which allows you to skip levels, teleport to areas, and acquire items. It also contains a save manager. This is for testing purposes, and can be activated by pressing 'm' key on your keyboard. On Android, tap the **T** button on the right edge of the screen to open or close it.

## Issues

This tool is incredibly new, and is mainly coded using Claude Code. Any bugs, issues, or glitches can be posted in the [issues](https://github.com/Hector6729/reflux-player/issues) section of the repository. Doing this for any bug / issue would enormously help the tool's development. 

## Not affiliated
Reflux Player is a fan project. It is not made, endorsed or supported by the makers of *Drunken Goddess Reflux*.
All rights to the game and its content stay with their owners.

## Licence
The code in this repository is under the Apache License 2.0 (see [LICENSE](LICENSE)). It covers this project's own code only,
not the game. Third-party software and its licences are listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
