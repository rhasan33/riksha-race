"""Download the CC0 textures and sky used by the game from Poly Haven.

Run from anywhere:  python3 tools/fetch_textures.py
Writes Assets/Textures/<slot>/{albedo,normal,ao}.jpg plus Assets/Textures/sky/sky.hdr,
and records where each came from in Assets/Textures/CREDITS.md. All Poly Haven assets are
CC0 (public domain), so no attribution is required; the credits file is a courtesy.
Uses only the Python standard library.
"""
import http.client
import json
import os
import sys
import time
import urllib.error
import urllib.request

API = "https://api.polyhaven.com"
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Textures")
HEADERS = {"User-Agent": "riksha-race-texture-fetch/1.0"}
RESOLUTION = "1k"

# slot -> keywords tried in order against asset ids (then tags) to pick a texture
TEXTURE_SLOTS = {
    "asphalt": ["asphalt_02", "asphalt_track", "asphalt"],
    "concrete": ["concrete_floor_02", "concrete_wall", "concrete"],
    "sidewalk": ["paving_stones", "pavement", "cobblestone", "tiles"],
    "plaster": ["painted_plaster_wall", "plastered_wall", "plaster"],
    "plaster2": ["dirty_plaster", "rough_plaster", "stucco", "plaster"],
    "brick": ["red_brick", "brick_wall", "brick"],
    "metal": ["corrugated_iron", "rusty_metal", "metal"],
    "fabric": ["fabric_pattern", "denim", "fabric"],
    "bark": ["bark_brown", "bark"],
}
SKY_KEYWORDS = ["kloofendal", "sunset", "evening", "sky"]

MAPS = {"albedo": ["Diffuse", "diff", "col_01"], "normal": ["nor_gl"], "ao": ["AO", "ao"]}


def fetch(url, timeout, attempts=5):
    """Read a URL fully, retrying dropped or truncated responses with backoff."""
    for attempt in range(attempts):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=HEADERS), timeout=timeout) as r:
                return r.read()
        except (http.client.IncompleteRead, urllib.error.URLError, ConnectionError, TimeoutError) as e:
            if attempt == attempts - 1:
                raise
            print(f"retrying {url}: {e!r}", file=sys.stderr)
            time.sleep(2 ** attempt)


def get_json(url):
    return json.loads(fetch(url, 60))


def download(url, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    data = fetch(url, 300)
    with open(path, "wb") as f:
        f.write(data)


def choose(assets, keywords, taken):
    ids = sorted(assets)
    for kw in keywords:
        for asset_id in ids:
            if asset_id not in taken and kw in asset_id:
                return asset_id
        for asset_id in ids:
            if asset_id not in taken and kw in " ".join(assets[asset_id].get("tags", [])):
                return asset_id
    return None


def file_url(files, names, ext):
    for name in names:
        entry = files.get(name, {}).get(RESOLUTION, {})
        if ext in entry:
            return entry[ext]["url"]
    return None


def main():
    credits = ["# Texture credits", "", "All textures and the sky are CC0 from https://polyhaven.com.", ""]
    textures = get_json(f"{API}/assets?t=textures")
    taken = set()
    for slot, keywords in TEXTURE_SLOTS.items():
        asset_id = choose(textures, keywords, taken)
        if asset_id is None:
            print(f"no texture found for {slot}", file=sys.stderr)
            continue
        taken.add(asset_id)
        files = get_json(f"{API}/files/{asset_id}")
        for out_name, names in MAPS.items():
            url = file_url(files, names, "jpg")
            if url:
                download(url, os.path.join(OUT, slot, f"{out_name}.jpg"))
        credits.append(f"- `{slot}`: [{textures[asset_id]['name']}](https://polyhaven.com/a/{asset_id})")
        print(f"{slot}: {asset_id}")

    hdris = get_json(f"{API}/assets?t=hdris")
    sky_id = choose(hdris, SKY_KEYWORDS, set())
    if sky_id:
        files = get_json(f"{API}/files/{sky_id}")
        url = files["hdri"][RESOLUTION]["hdr"]["url"]
        download(url, os.path.join(OUT, "sky", "sky.hdr"))
        credits.append(f"- `sky`: [{hdris[sky_id]['name']}](https://polyhaven.com/a/{sky_id})")
        print(f"sky: {sky_id}")

    with open(os.path.join(OUT, "CREDITS.md"), "w") as f:
        f.write("\n".join(credits) + "\n")


if __name__ == "__main__":
    main()
