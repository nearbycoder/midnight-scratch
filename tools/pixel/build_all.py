"""Regenerate every pixel-art asset, then write the Unity manifest and prune retired art.

    python3 tools/pixel/build_all.py            # run all packs + manifest
    python3 tools/pixel/build_all.py --manifest # manifest only
"""
import glob
import json
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from pixlib import ART_DIR, DATA_DIR, palette_check  # noqa: E402
from PIL import Image  # noqa: E402

PACKS = ["uikit", "icons", "cards", "station", "props"]
PACK_ARGS = {"station": ["bg", "port", "cast"]}   # station.py builds only the cast sheet by default


def run_packs():
    for p in PACKS:
        path = os.path.join(HERE, "packs", f"{p}.py")
        if not os.path.exists(path):
            print(f"!! missing pack {p}")
            continue
        print(f"== {p}")
        subprocess.check_call([sys.executable, path] + PACK_ARGS.get(p, []), cwd=HERE)


def write_unity_manifest():
    src = os.path.join(DATA_DIR, "art_manifest.json")
    m = json.load(open(src)) if os.path.exists(src) else {}
    entries = []
    for key in sorted(m):
        e = m[key]
        if not os.path.exists(os.path.join(ART_DIR, f"{key}.png")):
            continue
        entries.append({
            "key": key,
            "size": e.get("size", []),
            "border": e.get("border", []),
            "play": e.get("play", []),
            "screen": e.get("screen", []),
        })
    out = os.path.join(DATA_DIR, "art_manifest_unity.json")
    with open(out, "w") as f:
        json.dump({"entries": entries}, f, indent=1)
    print(f"manifest: {len(entries)} entries -> {out}")


def audit():
    bad = 0
    for p in sorted(glob.glob(os.path.join(ART_DIR, "*.png"))):
        im = Image.open(p).convert("RGBA")
        if palette_check(im, os.path.basename(p)):
            bad += 1
    print(f"palette audit: {bad} files off-palette")


if __name__ == "__main__":
    if "--manifest" not in sys.argv:
        run_packs()
    write_unity_manifest()
    audit()
