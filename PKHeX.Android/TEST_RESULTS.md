# PKHeX Android preview 1: verification

Date: 2026-12-08

## Passed

- Built an installable ARM64 APK with .NET SDK 10.0.405, MAUI Android workload 10.0.0, Android API 36 and JDK 25.
- `aapt dump badging` reports package `org.pkhex.android`, version `0.1.0-preview.1`, minimum Android API 21 and native ABI `arm64-v8a`.
- `apksigner verify` accepted the APK signature (v1/v2/v3).
- The GitHub Actions workflow is present on `android-development`; GitHub created a failed push run without starting any jobs or providing logs. The same commit's APK was built and verified locally and is the binary attached to the pre-release.
- Installed and launched that ARM64 APK on an Android API 36 x86_64 emulator with ARM64 translation; the app process stayed alive and no app crash appeared in logcat.
- On the emulator, opened the repository's `Tests/PKHeX.Core.Tests/TestData/SM Project 802.main` via the Android file picker. PKHeX.Core identified Moon, Gen 7, 32 boxes with 30 slots each, and the UI rendered loaded Pokémon and sprites.
- Opened the selected Guzzlord in the editor, changed its nickname to `QAmon`, applied the change to its box slot, exported a new save through the Android document picker, reopened that file, and confirmed the nickname persisted.
- Exported the original input bytes as a backup. The backup SHA-256 matched the loaded file byte-for-byte (`E7918B59288786CA7CFCE808FB3F2B424EDD76FBB15FD16CBC992870B3717850`).
- The original test save stayed unchanged during the app flow; its SHA-256 remained `E02BB1AA23C851EF48A3548BE26F658E648B3168A4CA4FEFA53A1D79DD68B3E1`.
- A separate temporary `PKHeX.Core` harness parsed the sample, edited a boxed Pokémon, serialized it with `SaveFile.Write()`, reopened the result, and confirmed that the edit persisted. It also reopened the app-exported file and found `QAmon`.

## Scope not verified

- The full save/edit/export/reopen flow ran on the x86_64 emulator build. The ARM64 APK itself was installed and launched there, but the full flow was not repeated on that ABI.
- No physical device was available.
- Full legality analysis and generation-specific editor constraints are not implemented in this preview; see `RELEASE_NOTES.md`.
