"""Generate SOURCES.md + _source_index.json from the build manifest and source metadata."""
import json, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
BASE = os.path.dirname(HERE)
man = json.load(open(os.path.join(HERE, "_manifest.json"), encoding="utf-8"))
meta = json.load(open(os.path.join(BASE, "_raw", "_meta.json"), encoding="utf-8"))

CATS = [("Appliances", "Appliances / household machines"),
        ("Power", "Power cut and lighting"),
        ("Footsteps", "Footsteps on tile"),
        ("Ambience", "Indoor / night ambience"),
        ("Entity", "The entity and player body"),
        ("Props", "Props, doors and switches")]

used = {}
for m in man:
    for s in m["sources"]:
        used[s] = meta[s]

order = {c: i for i, (c, _) in enumerate(CATS)}
man.sort(key=lambda m: (order.get(m["file"].split("/")[0], 99), m["file"]))
total = sum(m["bytes"] for m in man)

L = []
L.append("# RIDEHLI - staged audio: sources, licences and edits\n")
L.append("Staged set for the flat at night. %d mono OGG Vorbis files, %d Hz, "
         "%.2f MB total (%.1f s of audio). Nothing here is imported into `Assets/` yet - "
         "it is a staging shelf for the audio lead to review, trim and wire up.\n"
         % (len(man), man[0]["sr"], total / 1048576, sum(m["dur"] for m in man)))
L.append("## Licence rule applied\n")
L.append("* Every recorded file is **CC0 1.0 (public domain)**. Each freesound item page was "
         "fetched and checked for `creativecommons.org/publicdomain/zero/` before the preview "
         "was downloaded; the search was also pre-filtered to CC0. No CC-BY-NC, no "
         "'personal use only', no sampling-plus, no BBC Sound Effects.\n")
L.append("* Everything marked **generated** was synthesised here with numpy "
         "(`_tools/build.py`) and is owned by this project: no third-party rights, no "
         "attribution owed.\n")
L.append("* freesound previews are used, not the original uploads: they are the same recording "
         "at a lower bitrate, and they carry the same licence. They are 48 kHz mono/stereo "
         "previews, downmixed to mono here.\n")
L.append("* No attribution is legally required for CC0. Credits are still listed below and "
         "should be kept in the project as provenance if a credits screen is added.\n")

L.append("## Files\n")
L.append("| File | What it is | Source (author / title / link) | Licence | Edits |")
L.append("|---|---|---|---|---|")
for m in man:
    if m["generated"] or not m["sources"]:
        src = "generated for this project"
        lic = "project-owned"
    else:
        parts = []
        for s in m["sources"]:
            v = meta[s]
            parts.append("%s - %s ([%s](%s))" % (v["author"], v["title"].rsplit(" by ", 1)[0],
                                                 "freesound.org/s/" + s, v["page"]))
        src = "<br>".join(parts)
        lic = "CC0 1.0"
    L.append("| `%s` | %s (%.2fs) | %s | %s | %s |" %
             (m["file"], m["what"], m["dur"], src, lic, m["edits"]))
L.append("")

L.append("## Contents by category\n")
for c, label in CATS:
    rows = [m for m in man if m["file"].startswith(c + "/")]
    if not rows:
        continue
    L.append("**%s** (%d files, %.0f KB)\n" % (label, len(rows),
                                               sum(r["bytes"] for r in rows) / 1024))
    for r in rows:
        L.append("* `%s` - %s" % (r["file"].split("/")[-1], r["what"]))
    L.append("")

L.append("## Loops\n")
L.append("These are seamless: the material just past the cut is cross-faded into the head, and "
         "every amplitude modulation is locked to an integer multiple of the loop length, so "
         "Unity's AudioSource.loop will not tick.\n")
for m in man:
    if "loop" in m["file"]:
        L.append("* `%s` - %.2fs" % (m["file"], m["dur"]))
L.append("")

L.append("## Levels\n")
L.append("One-shots are peak-normalised with a limiter so nothing clips after Vorbis decode; "
         "loops are RMS-normalised to sit under dialogue. Feet: run rms -24, walk rms -26, "
         "sneak rms -28 (i.e. the sneak set is intrinsically quieter, not just turned down at "
         "runtime). Ambience beds sit at rms -28 to -32 so they can be one-shotted loud.\n")

L.append("## Import notes (Unity)\n")
L.append("* OGG Vorbis is decoded natively by Unity on Android; import unchanged.\n")
L.append("* Short one-shots (<1s): Load Type = Decompress On Load, Force To Mono = on, "
         "Compression = Vorbis 70.\n")
L.append("* Loops and the long beds: Load Type = Compressed In Memory, Vorbis quality ~60.\n")
L.append("* Footstep/sneak/walk/run sets are consistent in level, so a single AudioSource "
         "volume works across all variants; randomise with a round-robin, never the same "
         "variant twice in a row (it reads as robotic).\n")

L.append("## Gaps and caveats\n")
L.append("* The cooker whistle is a **stovetop kettle** whistle (freesound 507937) - the only "
         "near-pure, high-tonality whistle available under CC0. It is a gas-jet whistle like a "
         "cooker's, at 2.2-3.2 kHz, and it rises in pitch as pressure builds, which is the "
         "behaviour needed. If the exact Indian cooker timbre matters, a real recording has to "
         "be made; no CC0 recording of an Indian pressure cooker whistle existed.\n")
L.append("* The run footsteps are rubber-soled shoes on tile (freesound 170501), not bare "
         "feet: there is no CC0 barefoot-tile *running* set. They are band-limited and short, "
         "and read fine at game speed.\n")
L.append("* `neighbour_tv_through_wall_loop` is a real room-tone recording with muffled music "
         "and bass (CC0). It is low-passed to 650 Hz, so speech is unintelligible - it cannot "
         "carry a copyrighted line even by accident.\n")
L.append("* Not done here: no loudness pass in Unity's mixer, no reverb send, no distance "
         "attenuation curves, no 3D one-shots. Those are engine-side and need the real scene.\n")
L.append("* Nothing has been listened to by a human. Each file was verified analytically "
         "(decodes cleanly, mono 44.1 kHz, no NaN/clipping, trimmed silence, loop-seam "
         "discontinuity measured, spectral centroid and dominant frequency checked against the "
         "intended character). A listening pass is the first thing to do before import.\n")

L.append("## Reproducing\n")
L.append("```\npython _tools/fetch_all.py   # re-downloads the CC0 previews listed in "
         "_source_index.json into _raw/\npython _tools/build.py       # regenerates every file "
         "above from _raw/\npython _tools/qa.py          # level / trim / loop-seam checks\n"
         "python _tools/gen_sources.py # rewrites this file\n```\n")
L.append("`_raw/` (the 25 downloaded previews) is deliberately not kept: it is 11 MB of "
         "intermediate material and `fetch_all.py` rebuilds it from `_source_index.json`, "
         "which records id, author, title, licence and page URL for every recording used.\n")

out = os.path.join(BASE, "SOURCES.md")
open(out, "w", encoding="utf-8").write("\n".join(L))

idx = {k: {"author": v["author"], "title": v["title"].rsplit(" by ", 1)[0],
           "license": v["license"], "page": v["page"], "preview": v["url"]}
       for k, v in used.items()}
json.dump(idx, open(os.path.join(HERE, "_source_index.json"), "w", encoding="utf-8"),
          indent=1, ensure_ascii=False)
print("wrote", out, "and _source_index.json (%d sources)" % len(idx))
