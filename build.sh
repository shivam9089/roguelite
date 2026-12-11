#!/usr/bin/env bash
# Command-line entry point for everything the project needs. Unity must NOT have the project open.
#   ./build.sh scene     regenerate scenes, NavMesh and any missing prefabs/data
#   ./build.sh test      run edit mode + play mode tests
#   ./build.sh webgl     WebGL build + Builds/Arena-WebGL.zip ready for itch.io
#   ./build.sh mac       macOS app
set -euo pipefail
cd "$(dirname "$0")"
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity}"
mkdir -p Logs

run() { "$UNITY" -batchmode -projectPath . -logFile "Logs/$1.log" "${@:2}"; }

case "${1:-}" in
  scene)
    run scene -executeMethod Roguelite.EditorTools.ArenaBuilder.BuildFromCommandLine ;;
  test)
    for platform in EditMode PlayMode; do
      run "test-$platform" -runTests -testPlatform "$platform" -testResults "Logs/results-$platform.xml"
      echo "$platform: $(grep -o '<test-run [^>]*' "Logs/results-$platform.xml" | grep -o 'passed="[0-9]*"\|failed="[0-9]*"' | tr '\n' ' ')"
    done ;;
  webgl)
    run build-webgl -executeMethod Roguelite.EditorTools.BuildScript.BuildWebGLFromCommandLine
    rm -f Builds/Arena-WebGL.zip
    (cd Builds/WebGL && zip -qr ../Arena-WebGL.zip .)
    echo "Ready to upload: Builds/Arena-WebGL.zip ($(du -h Builds/Arena-WebGL.zip | cut -f1))" ;;
  mac)
    run build-mac -executeMethod Roguelite.EditorTools.BuildScript.BuildMacFromCommandLine
    echo "Built: Builds/macOS/Arena.app" ;;
  *)
    echo "usage: $0 scene|test|webgl|mac"; exit 1 ;;
esac
