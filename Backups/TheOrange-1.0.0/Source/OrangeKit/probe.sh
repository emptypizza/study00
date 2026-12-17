#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(awk 'NR==1 {print $2}' ProjectSettings/ProjectVersion.txt)
bin=${MONOBIN:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge/bin}
mkdir -p Artifacts/Trial
"$bin/mcs" -langversion:latest -optimize+ -r:System.Web.Extensions -out:Artifacts/Trial/probe.exe Assets/TheOrange/Runtime/Model/*.cs OrangeKit/Tests/*.cs
exec "$bin/mono" Artifacts/Trial/probe.exe "$@"
