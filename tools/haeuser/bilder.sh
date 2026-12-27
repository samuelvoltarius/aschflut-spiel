#!/bin/bash
# bilder.sh "haus art nr" ...: nacheinander rendern
cd "$(dirname "$0")";for q in "$@";do "/c/Program Files/Blender Foundation/Blender 5.0/blender.exe" -b --factory-startup -P hausbild.py -- $q 2>&1 | grep -aE "^BILD|Error|line [0-9]";done
