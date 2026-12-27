# Aschflut

Ein Fantasy-Rollenspiel in Unity mit lebendigem Dorf, Wirtschaftskreisläufen und eigenem Server für eine gemeinsame Welt.
**In Arbeit:** Das ist ein Entwicklungsstand mit bekannten Fehlern, kein fertiges Spiel.

## Aufbau

| Ordner | Inhalt |
|---|---|
| `Spiel`, `Atelier`, `Buehne`, `Menues`, `Ablauf.cs` | Spielcode (C#) |
| `Resources`, `StreamingAssets` | Bilder, Klänge, Formen und Daten |
| `Unity-Projekt` | Szenen, Modelle, Shader-Einstellungen und Projekteinstellungen |
| `Server` | Server für die gemeinsame Welt (Python) |
| `Website` | Website mit Konto und Verwaltung (Python) |
| `tools` | Werkzeuge für Modelle, Musik und Texte |

## Selbst bauen

1. Mit [Git LFS](https://git-lfs.com) klonen, zusammen rund 2 GB.
2. `python zusammensetzen.py` ausführen. Das legt den Ordner `Bauprojekt` an.
3. `Bauprojekt` mit Unity 6000.6.4f1 öffnen und die Szene `Assets/Aschflut/Szenen/Aschflut.unity` laden.

Entwickelt und geprüft wird unter Windows mit DirectX 11. Einige Hilfsprogramme in `tools` enthalten feste Pfade, die du anpassen musst.

## Rechte

Alle Rechte vorbehalten. Du darfst den Code ansehen, aber ohne Erlaubnis nicht weiterverwenden.
Für fremde Inhalte gelten deren eigene Lizenzen, siehe [`Lizenzen`](Lizenzen/Fremde-Inhalte.md).
