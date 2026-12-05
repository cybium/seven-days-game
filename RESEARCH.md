# Research

| Comparable | Complete loop and lesson |
|---|---|
| [Trivia Murder Party](https://www.jackboxgames.com/games/trivia-murder-party/) | Quiz, penalty minigames, escape race. Avoid general knowledge and generic punishment. |
| [The Ghost](https://play.google.com/store/apps/details?id=com.Gameplier.TheGhost) | Co-op tasks and escape from haunted maps. Keep our loop focused on social interpretation rather than navigation. |
| [Paranormal: Multiplayer Horror](https://play.google.com/store/apps/details?id=com.paranormal.multiplayer) | Office blackout, co-op puzzles, evade and escape. Mobile horror plus riddles alone is not differentiation. |
| [WE ARE SO DEAD](https://store.steampowered.com/app/4796830/WE_ARE_SO_DEAD) | Collect relics, dead learn the demon's true name, living spell it back, banish before sunrise. The living/dead knowledge split is not unique. Focus on recurring broadcasts, conflicting personal room perceptions and voluntary individual escape rather than relics or spelling. |
| [Content Warning](https://landfall.se/content-warning) | Gear up, film danger, extract, watch the recording and earn views. Use the TV as an authored clue source before considering a player highlight reel. |
| [We Were Here](https://store.steampowered.com/app/582500/) | Split locations and complementary clues communicated by walkie-talkie. Our target is shared geometry, differing perception and indirect signalling. |
| [Phasmophobia](https://store.steampowered.com/app/739630/Phasmophobia/) | Investigate, gather evidence and identify the ghost; prop effects alone will not distinguish us. |

- [Unity FPS sample](https://github.com/Unity-Technologies/U6-First-Person-Multiplayer): 6000.3.5f2 baseline, NGO 2.12.0, MPS 2.2.3, Vivox and additional packages. Reference only; Android not independently verified for this sample.
- [Boss Room v3.0.0](https://github.com/Unity-Technologies/com.unity.multiplayer.samples.coop/releases/tag/v3.0.0), commit e9b7732: Unity 6000.0.52f1, NGO 2.4.3 and Transport 2.5.1; Android documented upstream, connection code separates LAN and Relay. Large RPG and Git LFS are unnecessary.
- [Mirror v96.11.6](https://github.com/MirrorNetworking/Mirror/commit/ff17fbdad17dd9229a9fb1e1ffd7ee58ce33e1f8): MIT, maintained, KCP LAN; internet needs a suitable transport/relay. Do not combine with NGO.
- [Unity Relay](https://docs.unity.com/en-us/mps-sdk/tutorials/relay-and-ngo) and [UGS pricing](https://unity.com/products/gaming-services/pricing): investigate only after LAN. No service billing enabled.
- [GitHub runner limits](https://docs.github.com/en/actions/reference/runners/github-hosted-runners), [Actions billing](https://docs.github.com/en/billing/concepts/product-billing/github-actions), [GameCI activation](https://game.ci/docs/github/activation/): start with pure C# tests on standard public runners. Unity runner activation must be proven separately. For headless Blender use CPU, manual runs, bounded render jobs and short artifact retention. No workflows requiring secrets yet.
