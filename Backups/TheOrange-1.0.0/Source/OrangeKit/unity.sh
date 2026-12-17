#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
root="$PWD"
out="$root/Artifacts"
mkdir -p "$out"
version=$(awk 'NR==1 {print $2}' ProjectSettings/ProjectVersion.txt)
u=${UNITY:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}
if [[ -f Temp/UnityLockfile ]] && lsof Temp/UnityLockfile >/dev/null 2>&1; then
  echo "Project is open. Use Tools > The Orange inside Unity." >&2
  exit 2
fi
task=${1:?Use setup, edit, play, android, mac or web}
shift
unset ANDROID_HOME ANDROID_SDK_ROOT ANDROID_AVD_HOME
log="$out/$task.log"
trap 'echo "See $log" >&2; grep -Ei "(error CS|failed!|exception|aborting batchmode)" "$log" | tail -12 || true' ERR
args=(-projectPath "$root" -batchmode -logFile "$log")
case "$task" in
  edit|play)
    mode=EditMode
    if [[ $task == play ]]; then mode=PlayMode; else args+=(-nographics); fi
    if [[ -e "$out/$task.xml" ]]; then
      mkdir -p "$out/History"
      mv "$out/$task.xml" "$out/History/$task-$(date +%s).xml"
    fi
    "$u" "${args[@]}" -buildTarget StandaloneOSX -runTests -testPlatform "$mode" -testResults "$out/$task.xml" "$@"
    python3 -c 'import sys,xml.etree.ElementTree as et; r=et.parse(sys.argv[1]).getroot();print(r.attrib);assert int(r.get("passed"))>0 and r.get("result")=="Passed"' "$out/$task.xml"
    ;;
  setup|mac|web|android)
    target=StandaloneOSX
    case $task in
      setup) method=Setup ;;
      mac) method=Mac ;;
      android) target=Android; method=Android ;;
      web) target=WebGL; method=Web ;;
    esac
    "$u" "${args[@]}" -quit -buildTarget "$target" -executeMethod "NightOrchard.Editor.BuildOrchard.$method" "$@"
    grep -E '^ORCHARD_(BUILD|SETUP)' "$log"
    ;;
  *) echo "Unknown task $task" >&2; exit 2 ;;
esac
