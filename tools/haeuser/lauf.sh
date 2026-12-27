#!/bin/bash
# lauf.sh SKRIPT NAMEN...: ein Blender mit einem Kern, nur die wichtigen Zeilen
cd "$(dirname "$0")";s=$1;shift;python -X utf8 warten.py||exit 1
"/c/Program Files/Blender Foundation/Blender 5.0/blender.exe" -b --factory-startup -t ${KERNE:-1} -P "$s" -- "$@" 2>&1 | grep -aE --line-buffered "^HAUS|^SICHT|^PRUEF|^TABELLE|^TEIL|^BILD|^  |Error|line [0-9]"
