#!/bin/sh
# Copy the Unity Web build (builds/WebGL) into the GitHub Pages site at docs/play/, dropping files from older builds.
set -e
cd "$(dirname "$0")/.."
test -f builds/WebGL/index.html || { echo "No web build. Run ProjectSetupAndBuilder.BuildWebGL first." >&2; exit 1; }
mkdir -p docs/play
rsync -a --delete builds/WebGL/ docs/play/
du -sh docs/play
