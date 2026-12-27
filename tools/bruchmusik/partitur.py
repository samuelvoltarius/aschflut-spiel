"""Glockenbruch · Die fehlende Rippe. Original 32-bar score in D, 80 bpm.

The three parts run on one shared timeline. Breathing room in the upper parts
of the camp music leaves space for the horn's answer at the summit.
"""
import sys
from raum import BEAT, Orchestra, bronze, write


# Bass, second voice, third voice, paired open-string pitches and upper colour.
VOICING = {
    "D": (38,45,50,57,62,69), "d": (38,45,53,57,62,65),
    "x": (38,46,55,58,63,67), "e": (39,46,55,58,62,67),
    "b": (34,41,50,57,62,65), "g": (31,43,50,55,58,62),
    "a": (33,45,52,57,62,64), "c": (36,43,51,55,60,63),
    "C": (36,43,52,55,60,67), "f": (41,48,53,57,60,65),
    "u": (38,43,50,55,58,65), "s": (38,45,52,57,62,67),
}
HARMONY = [VOICING[k] for k in "Ddxd bgea gebC dfue bCds fxga Ddcb gexa".replace(" ", "")]
assert len(HARMONY) == 32

HAND = ("EthnicLargeHand_hit_mp_1", "EthnicLargeHand_hit_mp_2")
PALM = ("EthnicLargeHand_hit_f_1", "EthnicLargeHand_hit_f_2")
OPEN = ("ethnicLowOpen_hit_mp_1", "ethnicLowOpen_hit_mp_2")
SLAP = "ethnicHigh_hit_mp_1"
MUTE = "ethnicLow_hit_mp_1"
BRUSH = "EthnicLargeHand_brush_1"
WOOD = ("slitdrum1_mp_1", "slitdrum1_mp_2")
SEED = ("shake1", "shake3", "shake5")
CYM = "susp_hit_softmall_p"


def phrase(stage, voice, notes, pan, gain, space, rise=.16, tail=.29, shade=5400, cents=0):
    for at, pitch, length, weight in notes:
        stage.play(voice, at, pitch, length, weight*gain, pan, space, rise, tail, shade=shade, cents=cents)


def camp():
    s = Orchestra(seed=74193)
    # The low root occasionally drops away above the forest. Close bow voices
    # move independently of the harp's pulse, with staggered changes of bow.
    for bar, (root, fifth, middle, high, top, colour) in enumerate(HARMONY):
        at = 4*bar
        arc = (1,.83,.88,.79,.90,.93,1,.84)[bar % 8]
        if bar not in (1, 13, 19, 25):
            dur = 7.72 if bar in (0, 18, 24) else 3.80
            gain = .31 if bar in (11, 12, 16, 23, 28, 29) else .265
            s.play("bass",at,root,dur,gain*arc,.05,.33,.51,.73,shade=1650)
        if bar not in (3,10,14,21,24,30):
            s.play("cello",at+(.25 if bar%3==2 else .06),fifth,3.54,.236*arc,.25,.49,
                   .62,.71,shade=3220)
        if bar not in (0,5,8,13,16,24,29,31):
            s.play("viola",at+.11,middle,3.72,.153*arc,-.31,.57,.72,.69,shade=3530)
        if bar in (0,4,8,14,16,20,24,28):
            s.hit(at, "bdrum_mp_1", .129 if bar!=14 else .095, .03, 3.8, .70, 1650)
        if bar in (2,7,9,13,19,21,26,29):
            s.hit(at+1.54, BRUSH, .10, -.37, -2.7,.58,3200)

    # A bronze partial sweeps through the interval A – D – E-flat. Heard at
    # another scale, the same broken casting hangs above the summit.
    for beat, key, gain, pan in (
        (.04,50,.255,.12), (5.5,57,.114,-.40), (8,51,.197,.26),
        (22,50,.108,-.28), (32,43,.19,.28), (38.5,50,.115,-.25),
        (60,51,.158,.22), (64,46,.224,-.22), (73,50,.108,.41),
        (94.5,45,.185,-.11), (96,50,.235,.20), (104,51,.165,-.43),
        (117.5,55,.081,.11), (123.5,50,.085,-.25)):
        s.add(beat*BEAT,bronze(key,7.1,crack=.69,soft=.85,seed=int(400+beat)),gain,pan,.83)

    # Individual plucks rather than a repeating arpeggiator. The lowest notes
    # are doubled by an octave resonance on the far side of the valley.
    figures = [
        [(0,38),(.16,45),(1.54,57),(2.93,62)], [(1.48,65),(2.04,64),(3.50,62)],
        [(.03,46),(.13,51),(.46,63),(2.53,58)], [(0,57),(1.53,53),(2.91,50)],
        [(0,41),(.10,46),(1,50),(2.48,57),(3.48,62)], [(.51,58),(2.54,55)],
        [(0,39),(.15,46),(1.52,55),(2,53)], [(.48,52),(1.53,50),(3,45)],
        [(0,43),(.13,50),(1.51,58)], [(1.03,55),(3.45,51)],
        [(0,46),(2.03,53),(2.49,57)], [(1.50,55),(3.50,52)],
        [(.01,38),(.09,45),(1.47,50)], [(.99,57),(2.46,60),(3,65)],
        [(.11,55),(1.56,58),(3.50,62)], [(0,63),(1.49,58),(3.31,55)],
        [(0,46),(.12,50),(.23,53),(1.51,57),(3.50,62)],
        [(.01,60),(.50,55),(1.51,52),(2.46,50),(3,48)],
        [(0,45),(1.52,50),(2.05,57),(3.46,65)], [(1,64),(1.49,62),(3.49,57)],
        [(.02,41),(.08,48),(1.44,53),(2.49,60)], [(.48,58),(1.50,55),(2.9,51)],
        [(0,43),(.11,50),(2,55),(3.5,58)], [(.46,57),(1.95,52)],
        [(0,38),(.15,45),(1.48,57),(2.94,62)], [(1.51,65),(2.02,64),(3.42,57)],
        [(0,48),(1.24,51),(2.47,55),(3.01,63)], [(0,62),(1.52,57),(3.42,53)],
        [(0,43),(.12,50),(1.53,55)], [(1.56,51),(2.01,55),(3.49,58)],
        [(0,63),(1.49,62),(3.38,58)], [(.02,57),(1.56,52),(3.51,45)],
    ]
    for i, figure in enumerate(figures):
        for j, (off, key) in enumerate(figure):
            at = i*4+off
            weight = (.333 if j==0 else .236) * (1 if key>=50 else 1.07) * (.79 if 8<=i<=12 else 1)
            s.play("harp",at,key,2.4,weight,-.33,.57,tail=.64,shade=5100)
            if j==0 or (i+j)%4==0:
                echo = key+12 if key<48 else key
                s.play("harp",at+.738,echo,1.35,weight*.23,.57,.84,tail=.49,shade=2800,cents=-8)

    # Faint inner line answered by the breathy alto flute. Slow notes leave
    # bows and room reflections intact as a hunt enters or leaves the mix.
    phrase(s,"cello",[
        (1.42,57,1.42,.84),(2.95,62,2.13,1),(5.49,60,.75,.70),(6.47,57,1.38,.79),
        (8.10,58,2.22,1),(10.49,55,1.10,.77),(12,53,2.57,.82),
        (16.15,50,3.12,.84),(20.54,55,1.12,.80),(21.89,53,.81,.76),
        (23.05,50,.91,.65),(24.14,51,2.71,1.03),(27.1,50,1.65,.91),(29.20,45,2.30,.64),
        (51.46,57,3.98,.84),(55.87,55,3.1,.69),(60.21,51,2.47,.85),
        (74.53,53,1.33,.72),(76.15,52,2.01,.92),(78.46,50,2.10,.66),
        (81.57,57,1.78,.87),(83.91,58,1.52,1.01),(86.13,55,2.18,.87),
        (89.48,50,2.52,.83),(92.1,52,2.62,.65),
        (111.55,53,1.12,.72),(112.99,55,1.35,.96),(114.46,50,1.25,.78),
        (116.06,51,3.10,1),(119.81,50,3.29,.89),(124.3,45,2.7,.71)
    ], .105,.247,.52,.245,.35,3650)
    phrase(s,"flute",[
        (32.97,62,1.39,.81),(34.51,67,1.15,.88),(35.95,70,2.11,1),
        (38.39,67,.63,.88),(39.04,63,.68,.76),(40,62,1.94,.97),
        (42.54,60,.41,.72),(43.06,58,.69,.79),(44.08,60,2.24,.93),
        (46.50,64,.67,.83),(47.46,62,2.73,.69),
        (64.48,65,2.21,.85),(67.5,64,.39,.61),(68,67,1.35,.9),
        (69.51,64,.88,.79),(70.56,60,1.27,.68),(72.08,62,2.21,.78),
        (97.44,57,1.41,.84),(99.08,62,1.96,.97),(101.52,65,.93,.88),
        (102.51,62,1.25,.78),(104.04,63,2.01,.9),(106.38,60,.91,.76),
        (107.55,58,2.9,.78)
    ], .25,.18,.72,.12,.19,6200)
    phrase(s,"violin",[
        (4.39,69,3.02,1),(8.2,67,2.66,.92),(12.47,65,3,.78),
        (24.12,67,2.24,.91),(26.42,63,1.22,.84),(28,62,3.45,.77),
        (50.14,69,3.18,.88),(53.54,72,2.14,.89),(56.4,70,3.16,1),(60.05,67,3.23,.84),
        (73.04,69,4.76,.94),(78.08,67,1.54,.73),(80.07,65,3.71,1),
        (84.08,63,2.24,.81),(86.61,62,3.52,.72),(91.99,64,3.41,.68),
        (108.08,65,4.01,.82),(112.36,62,3.16,.71),(116.05,63,3.74,.84),
        (120.55,67,3.37,.79),(124.24,64,1.96,.72)
    ],-.49,.091,.89,.82,.62,4140)
    write("canto0",s.render(4.44,.655,.14),True)


def hunt():
    s = Orchestra(seed=5864)
    # Left and right hands. The gaps in the 3+3+2 cell move with the phrase.
    strokes = {
        "D":(PALM,.58,.04,1.75), "d":(HAND,.447,.03,1.51), "o":(OPEN,.407,-.183,-.90),
        "k":(SLAP,.221,.31,-2.16), "m":(MUTE,.209,-.30,-1.07), "r":(BRUSH,.152,.08,1.39),
        "w":(WOOD,.130,.38,-2.93), "s":(SEED,.042,-.51,-3.17),
    }
    rhythms = [
        "D..m..o..s.ko.m.", "d..w..D...m.o.s.", "D..m.ko.s..md.k.", "d..r....o..m..o.",
        "D..m..o..k..d..m", "D..m.d..o..w..r.", "D..m..o.o.m.d..k", "d..k..or..m.k.mo",
        "D..w..d..s.ko.m.", "d.m...o...k.d..m", "D..m.kd...ow..r.", "D.m.ko..d....o.m",
        "D..m..o..k..d..m", "d..w..o.d.m...k.", "D..m..o..kdm..o.", "D...k.m.o.r.m.ko",
        "D..w..o..k..d.m.", "D..k..o..mr.d.k.", "D..m..d.o..kd..r", "d..w..o...k.o..r",
        "D..m.kd..k..D..m", "d..r..o.d.m.k..o", "D.m.o..kd..mo..k", "D..r..o...m..oko",
        "D.r...o..w..d...", "d..m..o...r.m.k.", "D..m..d..k..d..w", "D..m.od...r.o.k.",
        "D.m.ko..D..m.or.", "D..w..d..k..o.m.", "D..m.ko..k..D.k.", "d...k.m.o.w.m.ko",
    ]
    # An accented / unaccented ostinato, changing register at the two crossings.
    pulses = ("023 6","035 67","0 2356","03 467","012 457","03 5 6","0 3457","02 4 67")
    for i, (root, fifth, middle, high, top, colour) in enumerate(HARMONY):
        at = i*4
        arc = (1,.88,.99,.81,.94,.87,1.07,.87)[i%8]
        for j, code in enumerate(rhythms[i]):
            if code==".":
                continue
            drum, vol, pan, pitch = strokes[code]
            s.hit(at+.25*j,drum,vol*arc,pan,pitch,.27 if code in "Dd" else .45)
        if i not in (3,7,15,23,24,25,31):
            for j in (2,5,9,14) if i%2==0 else (1,6,9,13):
                s.hit(at+.25*j,SEED,.029 if j%2==0 else .020,-.48,-5.7,.34,7800)
        if i%4 in (1,2,3):
            # A lighter answer above the skin resonance. Occasionally drag the
            # fingers across the rim just before a strong hand stroke.
            for j in ((3.62, 3.80) if i%4==3 else (.48, 1.36, 2.82)):
                s.hit(at+j,HAND,.195 if j>3 else .135,.34,7.59,.23,5360)
        if i in (0,4,8,12,16,18,22,24,28,30):
            s.hit(at, "bdrum_mp_1", .32, .018, 3.97,.55,2480)
        for p in pulses[(i + 2*(i//8))%len(pulses)].replace(" ",""):
            j=int(p)
            bass = root if root>=36 else root+12
            seq = (bass,fifth if i%2 else bass,bass,fifth,middle,fifth,bass,middle)
            gain = (.418,.168,.261,.385,.24,.172,.34,.23)[j] * arc
            s.play("short",at+j*.5,seq[j],.56,gain,.236,.34,tail=.23,shade=6260)
        if i%4 in (1,2) or i in (15,23,31):
            s.play("shakebow",at+.41,high,3.27,.139*arc,-.39,.70,1.36,.40,shade=6370)
        if i in (2,6,10,14,16,18,21,26,30):
            s.play("cello",at+.02,middle,2.87,.17,-.18,.54,.42,.45,shade=3980)
        if i%8==7:
            s.hit(at+3.46, CYM, .081, -.31, -5.3, .72)
    write("canto1",s.render(3.21,.615,.12),True)


def crown():
    s = Orchestra(seed=76148)
    # The antler call starts on the open fifth then turns the first bar's
    # A-D leap into a lower, descending answer. Leave a breath between calls.
    calls = [
        (0,50,1.32,1),(1.55,57,1.17,.92),(3,62,2.38,1.15),(5.51,60,.77,.84),
        (6.47,57,1.23,.93),(8.04,58,2.1,1.04),(10.45,55,.93,.89),(12,53,2.27,.88),
        (16,53,1.27,.86),(17.51,58,1.97,1),(20.04,55,1.48,.93),(21.77,53,.7,.76),
        (22.52,50,1.15,.83),(24,51,2.80,.99),(27.04,50,1.37,.86),(29.04,45,1.96,.77),
        (32.01,43,3.25,.88),(36.08,46,1.34,.83),(37.58,51,1.84,.77),
        (40.04,50,1.76,.73),(42.03,46,1.37,.71),(44.02,48,2.34,.81),
        (48.01,50,1.24,1),(49.55,57,2.18,.92),(52.01,60,1.5,1.01),(53.72,57,1.62,.83),
        (56,55,1.36,.98),(57.52,58,1.89,.88),(60,55,1.2,.92),(61.51,51,1.8,.78),
        (64.04,46,2.65,.88),(67.05,53,.69,.74),(68.01,55,1.40,.89),
        (69.53,52,1.38,.8),(71.02,48,.71,.64),(72.01,50,3.19,.99),
        (76.06,57,1.94,.86),(78.49,55,.88,.8),(80.01,53,1.33,.82),
        (81.53,60,1.99,1.07),(84.01,58,1.52,1.04),(85.78,55,1.78,.97),
        (88.03,50,2.21,.98),(90.51,55,1.01,.84),(92.02,52,2.66,.92),
        (96,50,1.23,1),(97.55,57,1.25,.96),(99.01,62,3.08,1.17),
        (102.55,60,1.71,.89),(104.52,55,1.1,.84),(106.01,51,1.33,.83),
        (108.02,53,2.17,.94),(110.55,50,.91,.79),(112,43,1.27,.87),
        (113.55,50,2.11,.96),(116.04,51,3.01,1.09),(119.53,55,2.18,.93),
        (122.02,50,1.45,.86),(124.01,45,2.94,.85)
    ]
    phrase(s,"call",calls,-.18,.364,.49,.108,.27,5800)
    response = [(at+.035,pitch-12,duration*.93,gain) for at,pitch,duration,gain in calls
                if pitch>=55 and duration>=1.14]
    phrase(s,"horn",response,.36,.166,.64,.20,.27,3370,-5)
    phrase(s,"violin",[
        (.1,69,2.54,.95),(3,74,2.29,1.1),(5.49,72,.72,.89),(6.48,69,1.07,.87),
        (8.03,70,2.21,1.02),(10.48,67,1.37,.91),(12,65,1.45,.92),(13.5,64,.70,.9),
        (14.33,62,1.41,.83),(16,65,3.17,1),(20,62,3.44,.86),(24,63,2.71,.9),(27,62,3.74,.82),
        (32,67,1.82,.84),(34,70,1.4,.89),(36,75,1.98,.99),(38.04,74,1.42,.94),
        (40,70,1.43,.95),(41.53,69,.96,.8),(42.51,65,1.13,.77),(44,67,2.53,.81),
        (48.09,69,3.32,.93),(52.11,72,1.64,.89),(54.02,69,1.52,.88),
        (56.1,70,2.1,1),(58.54,67,1.02,.85),(60,63,3.17,.86),
        (64.13,65,2.17,.98),(66.46,69,1.32,.78),(68,67,2.89,.84),
        (71.01,64,.77,.83),(72.01,65,3.32,.96),(76.11,64,3.31,.9),
        (80,65,1.21,.89),(81.51,72,2.09,1.05),(84.03,70,1.38,.98),(85.53,67,2.16,.95),
        (88.02,62,2.11,.98),(90.51,67,1.17,.85),(92.02,64,2.66,.9),
        (96.08,69,2.71,.93),(99.12,74,2.27,1),(101.57,77,1.97,1.09),
        (104.08,75,1.36,1.02),(105.53,72,1.46,.86),(108.09,74,2.6,.89),
        (111,70,1.43,.88),(112.54,67,2.72,.93),(116.03,63,2.79,1.01),
        (119.51,67,2.09,.94),(122,62,1.63,.88),(124.05,64,2.09,.81)
    ],-.43,.156,.66,.29,.35,5210)
    for i,(root,fifth,middle,high,top,colour) in enumerate(HARMONY):
        at = i*4
        if i%4!=3:
            s.hit(at,"bdrum_f_1",.456 if i%4==0 else .351,.04,4.85,.56,3480)
        if i%4 in (0,3):
            s.hit(at+1.5,PALM,.49,-.13,-1.39,.33)
            s.hit(at+3,OPEN,.367,.26,1.76,.44)
        else:
            s.hit(at+2.01,PALM,.445,.13,-1.62,.37)
        if i%8 in (2,5,7):
            for j, gain in enumerate((.17,.115,.237,.381)):
                s.hit(at+3+j*.246,HAND,gain,.16,2.14,.34)
        if i in (0,8,16,24,28):
            s.hit(at, CYM, .137, .31, -3.58, .54)
            s.add(at*BEAT,bronze(50 if i%3==0 else middle,5.1,.86,.34,i),.213,-.18,.85)
        if i%8 in (1,2,6,7):
            s.play("highbow",at+.21,colour,3.63,.099,.46,.54,.71,.24,shade=6300)
        s.play("cello",at,fifth,2.6,.139,.29,.41,.28,.44,shade=3540)
        # A second bow group catches the empty eighths in the hunting ostinato.
        for j in ((1,4,5,7) if i%2==0 else (1,2,4,6)):
            tone = (high,top,high,colour,top,high,top,high)[j]
            s.play("highshort",at+.5*j,tone,.49,.158 if j%3 else .198,-.25,.41,tail=.206,shade=6900)
    write("canto2",s.render(3.84,.605,.122),True)


if __name__ == "__main__":
    for index, render in enumerate((camp,hunt,crown)):
        if len(sys.argv)==1 or str(index) in sys.argv[1:]:
            render()
