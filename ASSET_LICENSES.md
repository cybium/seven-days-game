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

## Prop kit (2026-12-06)

`Assets/Ridehli/Art/Props/*.fbx` (34 household props, 29,430 tris) were generated in this project by a
Blender 5.3 script (`AssetStaging/Props/src/build_all.py`), so they are project-owned: no third-party
models, textures or scanned data. Materials are assembled from the six CC0 ambientCG textures above
(see `RidehliPropMaterials.cs`); UV0 and a packed lightmap UV1 are authored by the generator. Blender
itself is GPL software but its output is not covered by the GPL.

## Audio (2026-12-06)

`Assets/Ridehli/Resources/Audio/**` (46 mono OGG Vorbis files) comes from `AssetStaging/Audio`, whose
per-file sources, edits and licences are recorded in `AssetStaging/Audio/SOURCES.md`. Summary: 42 files
are **CC0 1.0** freesound recordings (fetched from freesound.org previews, downmixed to mono, band
limited and trimmed); 4 are project-generated (`inverter_beep_on_battery`, `powercut_starter_ping`,
`entity_drone_loop`, `entity_sting`, `entity_wet_creak` - all synthesised in this repo). They are
imported mono Vorbis q0.7, compressed in memory for one-shots and short loops, streaming for the long
ambience beds. No attribution is legally required for CC0; the per-file credits are kept for a future
credits screen.

Recordings used in the build (abbreviated; full table in SOURCES.md): SpliceSound footstep sets
(freesound 170501 / 260120 / 197404), kyles ceiling fan (455671) and motor pump (637715),
wlabarron whistle (507937), Jibanshil pressure cooker (536520), craigsmith steam (438641),
chungus43A mains hum (733736), bassmosphere relay (384701), Qvantor fluorescent flicker (881763),
Nox_Sound light buzz (553075), MrFossy crickets (521843), IENBA dogs (820267), SoundEnsemble Delhi
night atmo (509932), Artem_Zaitsev neighbour TV (761486), MoltenMustafa breath (327765), loudernoises
heartbeat (332819), perspektywa wardrobe (844103), Brighella door creak (196151), handygaber light
switch (499771), qubodup pot (859338), BenjaminNelan torch click (410360), AlecCorday metal cup
(181115), EntoClash steel clatter (569286).
