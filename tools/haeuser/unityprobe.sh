#!/bin/bash
# Importprobe in eigenem kleinem Projekt (Z/Unity-haeuser): Maße, Achsen und Detailstufen gegen teile.json
Z=D:/Aschflut;M=$Z/Unity-hdrp/Modelle/haeuser;U=$Z/Unity-haeuser
# legt das Probeprojekt bei Bedarf an; danach kann es gelöscht werden
mkdir -p $U/Assets/Editor $U/Assets/Teile $U/Packages $U/ProjectSettings;cp "$(dirname "$0")/unityprobe.cs.txt" $U/Assets/Editor/Probe.cs;[ -f $U/Packages/manifest.json ]||echo '{"dependencies":{"com.unity.modules.physics":"1.0.0","com.unity.modules.imageconversion":"1.0.0"}}' > $U/Packages/manifest.json
cp $M/teile.json $U/Assets/;cp $M/Teile/*.fbx $U/Assets/Teile/;cp $M/Moebel/*.fbx $M/Kleinteile/*.fbx $M/Haeuser/*.fbx $U/Assets/Teile/ 2>/dev/null
python -X utf8 $Z/Werkzeug/platz.py --erstes||exit 1
"/c/Program Files/Unity/Hub/Editor/6000.6.4f1/Editor/Unity.exe" -batchmode -nographics -quit -projectPath $U -executeMethod Probe.Lauf -logFile $U/probe.log;echo Code $?;grep -aE "^\[Haus\]|error CS" $U/probe.log|sort -u|head -20
