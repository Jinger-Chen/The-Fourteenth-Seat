#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
sdk="${UNITY_DOTNET:-/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/Resources/Scripting/DotNetSdk}"
out=$(mktemp -d)
refs=()
for f in "$sdk"/shared/Microsoft.NETCore.App/8.*/{System.*,netstandard,mscorlib}.dll; do refs+=("-r:$f"); done
"$sdk/dotnet" "$sdk"/sdk/8.*/Roslyn/bincore/csc.dll -nologo -noconfig -nostdlib -out:"$out/routes.dll" "${refs[@]}" Assets/Story/VisitorStory.cs Assets/Story/VisitorQuestions.cs Assets/Story/DialoguePrompt.cs Assets/Story/CorridorRules.cs Tests/Routes.cs
echo '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' > "$out/routes.runtimeconfig.json"
"$sdk/dotnet" "$out/routes.dll"
