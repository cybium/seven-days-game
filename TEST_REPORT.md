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

## First successful Android build: 2026-12-05, 22:52:53 IST

- The Unity Personal license passed actual Editor entitlement checks. A zero-byte orphaned lock from exit 198 was moved into ignored Logs after verifying no Unity Editor was running.
- Clean source at build start: 51ba1a93552f762947f9e4e8f1da96d296fc0cca. Unity 6000.3.28f1 resolved NGO 2.12.0 and Transport 2.7.4, compiled player scripts, generated and built the Greybox scene, and reported Build Finished, Result: Success.
- Local artifact: Builds/Android/SevenDays-debug.apk (27,542,162 bytes). SHA-256: 1A04D7A1F9BEB8908A2BA9C3732271D003B13EF204860D13771FD0031E6CBC60.
- Independent SDK verification passed: com.cybium.sevendays, launcher declared, ARM64 Unity/IL2CPP native libraries, valid APK signature.
- No authorized ADB device was present; install, launch, two-client LAN and all in-game gameplay remain unverified. Next: two actual desktop peers or desktop + Android when authorized. The later repository checkpoint records the generated scene and dependency lock, not a new APK build.

## First phone feedback and repair candidate

Owner reported that the original signed APK launched on Android but its 3D world was magenta, repeated errors appeared and host lobby reported zero. No device was connected to this Windows host at intake, so original Android logcat was unavailable. Static inspection: original project used built-in rendering and automatic Android API order, and created primitive meshes at runtime using an implicit default material. The repair candidate explicitly packages a GLES3-compatible material and initializes LAN separately, with local host registration and an automated host check. Exact causes of the reported runtime errors are not assumed from the screenshots.

New offline phase/answer/rescue core passed 26 standalone PowerShell checks, in addition to the existing 15 rules checks. This checkpoint is not yet compiled or tested on device. The original signed ARM64 APK is preserved.

## Offline Android candidate execution checks

- Build succeeded from 65b5af4134f8ced857bc70ddb2435550e4561d29. Signed debug APK: Builds/Android/SevenDays-offline-debug.apk, 49,062,113 bytes, SHA-256 3C2BF0DB00A507F86DB914DF840A9B6CCE1A3797D030FAAE76DACBF93CB0CB08. Package com.cybium.sevendays; min API 25; ARM64 plus x86-64; exporter and GLES3 shader compiled. Signature and manifest verified independently. No device or gameplay pass claimed.
- Disposable API 37 accepted both installs but its package manager would not resolve or explicitly start the verified exported activity. Multiple system_server restarts and unrelated system crashes were observed. No Unity app process ran in those probes; attribution to game code is unverified.
- Stopped only that verified project-specific API 37 AVD before attempting a second project-specific AVD. API 25 (installed Google APIs x86-64) exited before first boot with the older renderer and again with current SwiftShader and a smaller 1 GiB guest. No repeated blind retries; underlying cause of the second emulator exit is not established.
- Android runtime rendering, movement, collision, hunt, rescue and LAN host smoke remain pending. Next meaningful test needs an authorized physical USB ADB device. Harness supports both disposable AVDs; PowerShell parse passed, but emulator failures prevented the suite from running.
