# Roadmap and tasks

1. Environment audit, empty original project, public source review, editor and Android support.
2. Compile and run a two-client LAN room with host-controlled state.
3. Wire riddle turns, TV clue, local day phases, weighted hunt, death, ghost signal, escape and reset. Build APK.
4. Test a real two-player session; revise pacing and fairness before content production.
5. Expand to four players, seven days, remote sessions and optimized licensed original content.
6. Verify Android device performance and prepare a release candidate. No store publication without approval.

## Immediate execution queue

- [ ] Bootstrap: confirm the existing Unity 6000.3.28f1 install completes and that AndroidPlayer SDK, NDK and OpenJDK are present. Avoid concurrent installers. Missing license activation requires the owner only after a real license error.
- [ ] Build baseline without gameplay expansion: resolve packages, compile, generate and load the greybox scene, produce APK. Completion evidence: Unity exit/log, source commit, package ID, ARM64, APK bytes and SHA-256.
- [ ] Verify launch on an authorized Android target, or document the missing device separately. Verify a two-peer LAN connection (desktop plus Android is acceptable); no Relay or host migration yet.
- [ ] Fix geometry and sequential terminal ownership. Verify current-player-only submission, clean input on new round, and explicit continuation/outcome, then disconnect and reset.
- [ ] Verify hunt and clue-targeted spatial ghost hints with role-separated views and powers disabled during hunts. Verify independent day visuals with shared collision, individual escape, and a clean replay. Add visual TV clue and entity presentation after the basic loop works.

Only the prototype uses two correct answers to unlock escape; final design target remains Day Seven. Capture before/after test evidence in TEST_REPORT.md. A missing archive is not a project dependency.
