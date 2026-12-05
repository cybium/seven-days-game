# Asset provenance

No third-party assets, Ghost Haven materials, copied Unity samples, video, models, fonts or audio are committed. Use generated primitives and authored material first. Upstream Unity samples use Unity Companion License plus any separate asset notices; review per asset before redistribution. Mirror is MIT and is not included. Unity packages are declared as dependencies, not copied into this repository.

For each future asset record path, creator, source URL, revision/date, redistribution terms, notice obligations and modifications. Hold unclear assets out of Git.

## RIDEHLI look spike (2026-12-06)

All textures below were downloaded from ambientCG (https://ambientcg.com), which publishes them under
Creative Commons CC0 1.0 Universal (public domain dedication). Only the 1K JPG colour map is used; the
normal/roughness/AO maps were not imported. Files are imported as ASTC 6x6, max 1024 px, mipmapped.
No attribution is required; URLs are recorded for the audit trail.

| File in project | Source asset | URL | Licence | Modifications |
| --- | --- | --- | --- | --- |
| `Assets/Ridehli/Art/Textures/PaintedPlaster017_Color.jpg` | Painted Plaster 017 (1K JPG) | https://ambientcg.com/view?id=PaintedPlaster017 | CC0 1.0 | downsized to 1024 max, ASTC 6x6, tinted per material |
| `Assets/Ridehli/Art/Textures/Tiles141_Color.jpg` | Tiles 141 (1K JPG) | https://ambientcg.com/view?id=Tiles141 | CC0 1.0 | downsized to 1024 max, ASTC 6x6, tinted per material |
| `Assets/Ridehli/Art/Textures/Fabric066_Color.jpg` | Fabric 066 (1K JPG) | https://ambientcg.com/view?id=Fabric066 | CC0 1.0 | downsized to 1024 max, ASTC 6x6, tinted per material |
| `Assets/Ridehli/Art/Textures/Wood066_Color.jpg` | Wood 066 (1K JPG) | https://ambientcg.com/view?id=Wood066 | CC0 1.0 | downsized to 1024 max, ASTC 6x6, tinted per material |
| `Assets/Ridehli/Art/Textures/Metal032_Color.jpg` | Metal 032 (1K JPG) | https://ambientcg.com/view?id=Metal032 | CC0 1.0 | downsized to 1024 max, ASTC 6x6, tinted per material |
| `Assets/Ridehli/Art/Textures/Plastic004_Color.jpg` | Plastic 004 (1K JPG) | https://ambientcg.com/view?id=Plastic004 | CC0 1.0 | downsized to 1024 max, ASTC 6x6, tinted per material |

Everything else in the spike is generated: box/cylinder meshes, materials, the scene, the lightmaps,
the volume profile and the UI sprite (procedural circle texture at runtime). Fonts come from Unity's
built-in `LegacyRuntime.ttf` resource.
