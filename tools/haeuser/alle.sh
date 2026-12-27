#!/bin/bash
# alle.sh SKRIPT ANZAHL [Auswahl]: verteilt den Bau auf ANZAHL Blender ohne Fenster
s=$1;n=$2;shift 2;cd "$(dirname "$0")"
for i in $(seq 0 $((n-1)));do "/c/Program Files/Blender Foundation/Blender 5.0/blender.exe" -b --factory-startup -t 2 -P "$s" -- "$@" --teil $i/$n 2>&1 | grep -aE "^TEIL|^HAUS|^HUELLE|Error|error|line [0-9]|Traceback" & done;wait
