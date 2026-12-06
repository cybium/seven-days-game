"""Re-download every CC0 freesound preview listed in _source_index.json into _raw/.

Provenance is in _source_index.json; this script only fetches the preview URL that
each item page published, after re-checking the page still says CC0.
"""
import json, os, sys, re, urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
BASE = os.path.dirname(HERE)
RAW = os.path.join(BASE, "_raw")
UA = ("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
      "(KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36")


def get(url):
    req = urllib.request.Request(url, headers={"User-Agent": UA})
    return urllib.request.urlopen(req, timeout=90)


os.makedirs(RAW, exist_ok=True)
idx = json.load(open(os.path.join(HERE, "_source_index.json"), encoding="utf-8"))
meta = {}
for sid, v in idx.items():
    p = os.path.join(RAW, sid + ".ogg")
    if not os.path.exists(p):
        page = get(v["page"]).read().decode("utf-8", "replace")
        if "creativecommons.org/publicdomain/zero" not in page:
            print("REFUSED (licence changed):", sid, v["page"])
            continue
        data = get(v["preview"]).read()
        open(p, "wb").write(data)
        print("got", sid, len(data), v["title"][:60])
    meta[sid] = {"title": "%s by %s" % (v["title"], v["author"]), "author": v["author"],
                 "license": "CC0", "url": v["preview"], "page": v["page"],
                 "why": "", "bytes": os.path.getsize(p)}

json.dump(meta, open(os.path.join(RAW, "_meta.json"), "w", encoding="utf-8"),
          indent=1, ensure_ascii=False)
print("%d/%d sources present" % (len(meta), len(idx)))
