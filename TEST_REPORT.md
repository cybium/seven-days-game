# Evidence

Verified on the development host: Windows HP 245 G9, Ryzen 3 5425U (4 cores/8 threads), integrated Radeon, 7.35 GiB reported usable memory and 150.58 GiB free at inspection. Git and GitHub CLI executed and authenticated account matched the project owner. Unity Hub 4.0.2 was located as a packaged app. Android SDK platforms and ADB are present; this does not prove Unity Android support.

Not yet verified: editor licensing, Unity compilation, Android APK, device install, two-player LAN, gameplay loop or performance.

Windows PowerShell compiled RoundRules.cs via Add-Type and passed 15/15 smoke checks covering answer variants and deterministic noise-weighted selection. This is not a Unity or multiplayer test.

## Local greybox work in progress

Implemented in source: runtime greybox, direct LAN host/join, first-person controls, three typed riddles, per-player day visuals, a scripted TV clue placeholder, weighted hunt, death and knock-based ghost signalling, exit eligibility and reset, plus batch Android build tooling. This code is not yet compiled by Unity. No APK or device playtest exists. The Windows shell saw zero authorized ADB devices. PowerShell parsed the build helper and its missing-Editor path failed as expected.

GitHub Actions also passed the standalone rules smoke job for 2756a21. The development checkpoint is deliberately unverified in Unity. The existing installer is downloading; the first build queue is waiting and may expire before installation finishes. Do not restart either blindly.

APK verification tooling: Verify-Android.ps1 was exercised with three disposable local checks: a missing file and an unsigned fixture were refused; a signed structural fixture with the expected package, launch declaration and ARM64 ELF headers passed and emitted size and SHA-256. This fixture is not a game build and was never installed. Build-Android.ps1 records pre-build source commit and Unity-input status in the build-log .source.json sidecar. Next gate is the real Unity APK.

## Initial Android build attempt: 2026-12-05 17:00 UTC

- Installed and checked Unity 6000.3.28f1 (8f082d2fe476), Android Build Support, SDK Build Tools 36.0.0, SDK platforms 34-37, NDK 27.2.12479018 (r27c), and bundled OpenJDK 17.0.18.
- The 45-minute original build queue expired before install completed. The scheduled follow-up launched the first actual batch build after verifying the tools and absence of a running Editor.
- Source: bb89b2bde3f50bbc068ea3054cd265e2bdf49c12; Unity inputs clean at launch, as recorded in Logs/FirstAndroidBuild.log.source.json.
- Build failed before script compilation or scene generation. Logs/FirstAndroidBuild.log: "No valid Unity Editor license found. Please activate your license." Unity exit code 198. Android APK: not generated. Network/session tests: not run. ADB: zero authorized devices.
- Blocker: owner must sign in to Unity Hub on the development laptop and confirm an active eligible Unity Personal or existing applicable license. No blind retries. After activation, build with tools/Build-Android.ps1 using a new log path so the first failure is preserved.
