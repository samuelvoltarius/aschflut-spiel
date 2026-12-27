"""Nachschmieden (O97): Werte und reine Regeln. Gebucht wird in schmiede.py. Dieselben Zahlen wie Spiel/Gegenstandsstufe.cs (Spirale), durchgerechnet
in tools/fortschritt/spirale.py. test_nachschmieden.py vergleicht alle Werte. `guete` ist 0 bis 5 wie in stueck.guete, `stufe` wie in stueck.stufe.

HOECHSTE je Figur und Fach ist die höchste Stufe, die sie dort selbst erbeutet oder geschmiedet hat, und fällt nie. Gekauftes, Geschenktes und
Verschicktes zählt nicht, sonst würde ein geliehenes Stück den Flutstahl sparen.
"""
from stufen import HOECHST

STUECK_HOECHST = 26                     # für jede Figur; vor Stufe 20 gilt die eigene Stufe als Grenze
STAUB_JE_RANG = (0, 0, 1, 2, 3, 4)      # Schmiedestaub beim Zerlegen
STAUB_GRUND, STAUB_TEILER, STAUB_OBEN = 1, 4, 30
STAHL_STUFEN = (2, 2, 3, 3, 4, 4)       # Flutstahl für den Schritt auf 21 bis 26
KERN_STUFEN = (0, 0, 0, 0, 0, 1)        # Glockenkern
RUECKSTAND = 3
STAUB_JE_EISEN = 8                      # nur Einzelspiel: Eisen entsteht dort aus 4,5 Erz und 3 Kohle
STAUB_JE_ERZ = 1                        # nur am Server: Jeder Sieg gibt 1 Erz, mehr würde Zerlegen und Mühlenstaub überflüssig machen
STAHL_LOHN, KERN_LOHN = 15, 60          # Münzen für den Schmied
KERN_STAHL = 2                          # Flutstahl je Glockenkern
VERLIES_STAHL = (2, 3, 4)               # je Grad, nur auf Stufe 20
VERLIES_STAUB = (20, 30, 40)            # nur am Server: Funde sind dort zu selten, der Staub würde sonst zum Engpass
BOSS_STAHL = 1                          # Leittier, nur auf Stufe 20


def grenze(figur):
    """Bis hierher darf eine Figur dieser Stufe ein Stück heben. Eine eigene Schmiedstufe braucht sie dafür nicht."""
    return STUECK_HOECHST if figur >= HOECHST else figur


def im_rueckstand(figur, hoechste):
    """hoechste: sechs Werte, je Fach einer, 0 für noch nichts."""
    return figur-sum(min(HOECHST, h) for h in hoechste)/6 >= RUECKSTAND


def zerlegen(guete, rueckstand=False):
    """Schmiedestaub für ein zerlegtes Stück."""
    n = STAUB_JE_RANG[guete]
    return max(1, 2*n) if rueckstand else n


def kosten(stufe, figur, hoechste_im_fach=0, rueckstand=False):
    """(Staub, Flutstahl, Glockenkern) für eine Stufe mehr oder None, wenn die Grenze erreicht ist. Es kostet keine Münzen und misslingt nie."""
    if stufe >= grenze(figur):
        return None
    ziel = stufe+1
    if ziel <= HOECHST:
        return (1 if rueckstand else STAUB_GRUND+ziel//STAUB_TEILER), 0, 0
    if ziel <= hoechste_im_fach:        # an diesem Platz schon einmal geschafft: nur Staub
        return STAUB_OBEN, 0, 0
    return STAUB_OBEN, STAHL_STUFEN[ziel-HOECHST-1], KERN_STUFEN[ziel-HOECHST-1]
