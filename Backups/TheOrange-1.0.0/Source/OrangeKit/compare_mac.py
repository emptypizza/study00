#!/usr/bin/env python3
"""Compare the first playtest's game code and serialized content on macOS."""
import argparse
import os
from pathlib import Path
import plistlib
import re
import subprocess


PROJECT = Path(__file__).resolve().parents[1]


def game_data(app):
    with (app / "Contents" / "Info.plist").open("rb") as f:
        info = plistlib.load(f)
    if (info.get("CFBundleIdentifier"), info.get("CFBundleShortVersionString")) != ("com.gghf.theorange", "1.0.0"):
        raise ValueError(f"Expected The Orange 1.0.0 in {app}")
    return app / "Contents" / "Resources" / "Data"


def il(data, name, monodis):
    managed = data / "Managed"
    text = subprocess.check_output(
        [str(monodis), f"Orange.{name}.dll"], cwd=managed, text=True,
        env=dict(os.environ, MONO_PATH=str(managed)),
    )
    # Path-dependent module GUID and relocated static data are not instructions.
    text = re.sub(r"^(\.module .+ // GUID = )\{[0-9a-fA-F-]+\}$", r"\1{MVID}", text, flags=re.M)
    base = int(re.search(r"^\.data D_([a-fA-F0-9]{8}) ", text, re.M).group(1), 16)
    return re.sub(r"\bD_([a-fA-F0-9]{8})\b", lambda m: "D_" + str(int(m[1], 16) - base), text)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("original", type=Path, help="Path to TheOrange.app extracted from the first Mac ZIP")
    parser.add_argument("rebuilt", type=Path, nargs="?", default=PROJECT / "Builds/Mac/TheOrange.app")
    args = parser.parse_args()
    if args.original.samefile(args.rebuilt):
        raise ValueError("Provide two different app bundles")
    a, b = game_data(args.original), game_data(args.rebuilt)
    version = (PROJECT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[1]
    system = f"/Applications/Unity/Hub/Editor/{version}/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge/bin"
    monodis = (Path(os.environ.get("MONOBIN", system)) / "monodis").resolve()
    for name in ("Model", "Runtime"):
        original = il(a, name, monodis)
        if original != il(b, name, monodis) or "    .method " not in original:
            raise SystemExit(f"Game assembly differs: {name}")
        print(name, original.count("    .method "), "methods, matching IL and constants")
    files = {f.name for f in a.iterdir() if f.is_file()}
    if not {"level0", "sharedassets0.assets", "sharedassets0.assets.resS"} <= files:
        raise SystemExit("Missing scene or game assets")
    if files != {f.name for f in b.iterdir() if f.is_file()}:
        raise SystemExit("Different serialized data file lists")
    for name in sorted(files):
        x, y = (a / name).read_bytes(), (b / name).read_bytes()
        if name == "boot.config":
            pattern = rb"(?m)^build-guid=[0-9a-fA-F]{32}$"
            x, y = (re.sub(pattern, b"build-guid=BUILD", t) for t in (x, y))
        if x != y:
            raise SystemExit(f"Data differs: {name}")
    print("Match for game assemblies and", len(files), "top-level data files, ignoring build IDs and static data base.")
    print("This does not compare the native engine, code signature, or complete app bundle.")


if __name__ == "__main__":
    main()
