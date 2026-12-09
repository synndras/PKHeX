# PKHeX Android 0.1.0 Preview 1

Experimental Android build. This preview is intended for testing with personal save files and must not be used to distribute altered Pokémon.

## Included

- Android file picker import using the Storage Access Framework.
- Save identification and parsing through `PKHeX.Core`.
- Box navigation and storage grid based on the loaded save's own dimensions.
- Original PKHeX artwork assets loaded on demand.
- Editing of species, nickname, level, nature, ability ID, held-item ID, gender, language, IVs, EVs, moves, and original trainer IDs/name.
- Save As/export through the Storage Access Framework. The selected source file is never overwritten.
- Export of an untouched backup copy of the source bytes.
- A basic Pokémon structure/checksum check.

## Known limitations

- Only ARM64 Android APKs are built in this preview.
- Encounter and Cosmetic tabs are read-only placeholders; full legality analysis, Pokédex, batch tools, search, multi-select, box move/copy/clone/delete, and tablet split view are not implemented.
- Ability, item, move, and language fields currently use numeric IDs.
- Gender availability and other generation-specific restrictions are not fully constrained by the form; values are stored by `PKHeX.Core` and should be reviewed before export.
- The editor does not run full legality analysis. The validation action only reports the core entity validity/checksum status.
- No physical Android device was available. The ARM64 APK was installed and launched in an Android API 36 x86_64 emulator with ARM64 translation; the complete open/edit/export/reopen flow was exercised with the x86_64 build of the same source.
- APK builds use the Android debug signing key and are not Play Store releases.

## Install

Download the ARM64 APK artifact from the `Android preview APK` GitHub Actions run, enable installation for the download app when Android asks, and install it. Open a decrypted save exported by a compatible save manager. Use **Guardar** to export a new `_edited` file; the input file remains untouched.

## Build locally

Install .NET 10, the `maui-android` workload, Android SDK Platform 36, and JDK 17. Then run:

```powershell
dotnet restore PKHeX.Android/PKHeX.Android.csproj -r android-arm64
dotnet publish PKHeX.Android/PKHeX.Android.csproj -c Debug -f net10.0-android -r android-arm64 --no-restore -p:AndroidPackageFormat=apk
```

The app and `PKHeX.Core` are GPL-3.0-or-later. Existing sprite resources retain their upstream terms, described in the repository README.
