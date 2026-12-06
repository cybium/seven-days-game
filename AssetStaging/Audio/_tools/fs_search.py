"""Search freesound.org (public HTML, no login) for CC0 sounds.

Writes JSON lines of candidates: id, user, title, descr, ogg preview url,
duration, licence text scraped from the item page.
Usage: python fs_search.py "query" [max_pages]
"""
import sys, re, json, urllib.request, urllib.parse, html, io

UA = ("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
      "(KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36")


def get(url):
    req = urllib.request.Request(url, headers={
        "User-Agent": UA,
        "Accept": "text/html,application/xhtml+xml",
        "Accept-Language": "en-US,en;q=0.9",
    })
    with urllib.request.urlopen(req, timeout=45) as r:
        return r.read().decode("utf-8", "replace")


SORT = {"score": "score", "rating": "rating_desc", "downloads": "downloads_desc"}


def search(query, page=1, sort="score"):
    q = urllib.parse.quote_plus(query)
    url = ("https://freesound.org/search/?q=%s&f=license%%3A%%22Creative+Commons+0%%22"
           "&s=%s&si=1&page=%d" % (q, SORT.get(sort, "score"), page))
    doc = get(url)
    out = []
    # each result block contains data-mp3 / data-ogg and a title link
    for blk in doc.split('class="sound_filename')[0:]:
        pass
    # simpler: find all items around data-ogg
    for m in re.finditer(r'data-ogg="([^"]+)"', doc):
        ogg = m.group(1)
        sid = re.search(r"/previews/\d+/(\d+)_", ogg)
        if not sid:
            continue
        sid = sid.group(1)
        # title + user from nearest following anchors
        tail = doc[m.end():m.end() + 4000]
        t = re.search(r'href="/people/([^/]+)/sounds/%s/"[^>]*>([^<]+)</a>' % sid, doc[max(0, m.start() - 6000):m.end() + 4000])
        user, title = (t.group(1), html.unescape(t.group(2))) if t else ("", "")
        d = re.search(r'>(\d+:\d+)<', tail)
        out.append({"id": sid, "user": user, "title": title,
                    "ogg": ogg, "dur": d.group(1) if d else ""})
    return out


LIC_MAP = [
    ("publicdomain/zero", "CC0"),
    ("licenses/by-nc", "CC-BY-NC"),
    ("licenses/by/", "CC-BY"),
    ("licenses/sampling", "Sampling+"),
]


def item_license(sid):
    doc = get("https://freesound.org/s/%s/" % sid)
    lic = "UNKNOWN"
    for frag, name_ in LIC_MAP:
        if "creativecommons.org/%s" % frag in doc:
            lic = name_
            break
    name = re.search(r"<title>([^<]+)</title>", doc)
    descr = re.search(r'id="sound_description"[^>]*>(.*?)</div>', doc, re.S)
    dur = re.search(r'"duration"\s*:\s*([\d.]+)', doc) or re.search(r"(\d+):(\d\d)", doc)

    def clean(s):
        return html.unescape(re.sub(r"<[^>]+>", " ", s)).strip() if s else ""
    return {"id": sid,
            "title": clean(name.group(1)).replace("Freesound - ", "") if name else "",
            "license": lic,
            "descr": clean(descr.group(1))[:300] if descr else ""}


if __name__ == "__main__":
    q = sys.argv[1]
    pages = int(sys.argv[2]) if len(sys.argv) > 2 else 1
    res = []
    for p in range(1, pages + 1):
        try:
            res += search(q, p)
        except Exception as e:
            print("ERR page", p, e, file=sys.stderr)
            break
    for r in res:
        print(json.dumps(r, ensure_ascii=False))
