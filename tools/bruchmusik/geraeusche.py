"""Alpine wind, three creature calls, forging, discovery and the broken bell.

All effects use local synthesis. No real animal or human vocal recordings.
"""
import sys
import numpy as np
from scipy import signal
from scipy.interpolate import PchipInterpolator
from raum import SR, PI, Stage, band, bronze, clock, fade, hz, level, write


def shape(t, *knots):
    a = np.array(knots).reshape(-1, 2)
    return PchipInterpolator(a[:,0], a[:,1])(np.clip(t, a[0,0], a[-1,0]))


def normal(x):
    return x / level(x)


def noise(rng, t, lo, hi):
    return normal(band(rng.standard_normal(len(t)), lo, hi))


def phase(f):
    return np.cumsum(f) * (2*PI/SR)


def metal(rng, key, sec, ratios, damping=1, blow=.52):
    """Impulse excites both the flexing shell and the contact point."""
    t = clock(sec)
    sound = np.zeros_like(t)
    for r, amp, rate in ratios:
        f = key*r*rng.uniform(.997,1.003)
        if f>14500:
            continue
        bend = 1+.028*np.exp(-56*t)
        m = phase(f*bend)
        sound += amp*np.exp(-rate*t*damping)*(np.sin(m)+.38*np.sin(m*1.014))
    sound += noise(rng,t,480,9200) * blow * np.exp(-116*t)
    return sound*fade(t,.0009,sec*.19)


def gust(rng, sec, lo, hi, peak=.34):
    t = clock(sec)
    envelope = shape(t, 0,0, peak*sec*.62,.34, peak*sec,1, (peak+(1-peak)*.38)*sec,.48, sec,0)
    return envelope * (noise(rng,t,lo,hi) + .27*noise(rng,t,hi,hi*2.7)*envelope)


def wind():
    # Synthesize longer than a full period, then crossfade correlated frequency
    # bands with an equal-power overlap before placing wandering aeolian tones.
    sec, margin = 30, 4
    s = Stage(sec,True,80451)
    rng = s.rng
    t = clock(sec+margin)
    shared = noise(rng,t,72,270)
    for side in (-1,1):
        slow = shape(t,0,.7,1.2,.53,4,.28,7,.35,9.3,.83,12,.66,14,.32,17,.47,
                     19.3,.54,21,.85,23,.94,25,.48,27,.31,29,.41,32,.75,34,.5)
        wavering = np.interp(t,np.arange(0,35,.23),rng.uniform(.78,1.16,len(np.arange(0,35,.23))))
        speed = slow*wavering
        deep = noise(rng,t,58,344) * .58 + shared*.65
        air = noise(rng,t,270,930)*.43 + noise(rng,t,1100,4200)*.20
        x = deep * (.4+speed**1.25) + air * (speed**1.3+.36)
        x += noise(rng,t,1900,7600) * (.052 + .13*speed**2)
        roll = np.linspace(0, PI*.5, margin*SR)
        x[:len(roll)] = x[:len(roll)]*np.sin(roll)+x[-len(roll):]*np.cos(roll)
        s.add(0, x[:sec*SR], .307, side*.91,.15)
    for at, duration, freq, gain, pan in (
        (4.8,5.9,221,.055,.52),(8.2,3.8,287,.036,-.32),
        (17.2,6.3,146,.069,-.46),(19.3,5.5,443,.030,.48),(27.3,6.7,218,.049,.4)):
        u = clock(duration)
        angle = phase(freq*(.98+.047*np.sin(PI*u/duration)+.008*np.sin(4.9*u)))
        whistle = np.sin(angle)+.39*np.sin(angle*1.009)+.26*np.sin(angle*2.004)
        whistle *= .65+.33*noise(rng,u,0,3.5)
        s.add(at,whistle*fade(u,duration*.48,duration*.5),gain,pan,.55)
    for at,pan in ((2.5,-.51),(6.1,.55),(12.47,-.6),(21.63,.32),(24.8,-.4),(29.2,.45)):
        s.add(at,gust(rng,rng.uniform(1,2.4),250,1350,.61),.106,pan,.24)
    write("Wind",s.render(3.21,.56,.056,54),True)


def bell():
    s = Stage(7.25,False,8495)
    s.add(.031,bronze(50,7.19,1.29,.061),.73,.02,.88)
    s.add(.039,bronze(38,5.6,1.32,.41,103),.43,-.08,.72)
    s.add(.042,bronze(62,5.9,.87,.027,719),.281,.12,.92)
    strike = metal(s.rng,293.64,1.81,[(1,.64,9),(2.09,.63,7),(2.99,.41,8),
                   (3.98,.33,4),(5.07,.26,7),(7.15,.42,8),(9.71,.19,7)],blow=.81)
    s.add(.025,strike,.68,.018,.49)
    s.add(.05,gust(s.rng,.55,52,200,.14),.205,.09,.58)
    for t,p in ((.097,.31),(.143,-.43),(.62,.27),(.98,-.25)):
        x = metal(s.rng,370,.59,[(1,.45,8),(3.39,.24,7),(5.10,.14,18)],blow=.19)
        s.add(t,x,.15 if t<.2 else .056,p,.86)
    write("Glocke", s.render(5.41,.701,.107))


def forge():
    s = Stage(2.46, False, 12027)
    for at,key,gain,pan in ((.015,358,1,-.10),(.148,662,.21,.19),(.497,434,.75,.12)):
        tone = metal(s.rng,key,1.43,[(.52,.32,14),(1,.58,5),(2.07,.42,7),
            (2.96,.28,7),(4.33,.26,6),(6.13,.14,8),(8.2,.12,10),(12.96,.18,22)])
        s.add(at,tone,gain,pan,.35)
        s.add(at,gust(s.rng,.18,74,330,.18),.53*gain,-pan,.22)
    # The second strike sinks into the water trough.
    u = clock(1.62)
    for p in (-.43,.43):
        y = noise(s.rng,u,2200,14000)+.49*noise(s.rng,u,400,2100)
        y *= shape(u,0,0,.086,.89,.147,1,.45,.61,.89,.34,1.61,0)
        s.add(.714,y,.061,p,.23)
    for at in s.rng.uniform(.515,1.24,21):
        y = metal(s.rng,s.rng.uniform(1250,3500),.122,[(1,.73,82),(2.28,.6,50)],blow=.40)
        s.add(at,y,s.rng.uniform(.032,.096),s.rng.uniform(-.7,.7),.21)
    write("Schmiede", s.render(1.97,.70,.116))


def find():
    s = Stage(1.78,False,9103)
    for at,note,gain,pan in ((.013,57,.83,-.17),(.090,69,.56,.21),(.204,74,.69,-.06),
                              (.371,77,.46,.28),(.391,62,.32,-.23)):
        t = clock(1.18)
        shimmer = np.zeros_like(t)
        for k in range(1,11):
            w = 2*PI*hz(note)*(k+k**2*.00085)
            shimmer += (np.sin(w*t)+.56*np.sin(1.005*w*t))*np.exp(-t*(2.5+k*1.07))/k**1.11
        s.add(at,shimmer*fade(t,.002,.31),gain,pan,.58)
        s.add(at+.011,bronze(note+12,1.1,.60,.48,note),gain*.203,-pan,.50)
        s.add(at,gust(s.rng,.097,330,4300,.13),.139*gain,-pan,.29)
    s.add(.03, gust(s.rng,.41,660,2350,.67),.086,-.24,.36)
    write("Fund",s.render(1.58,.65,.109))


def crush():
    s = Stage(1.12, False, 10185)
    s.add(.012, gust(s.rng,.18,45,177,.19),.83,.022,.23)
    s.add(.004, gust(s.rng,.089,410,2690,.19),.5,.11,.29)
    for at,f,vol in ((.013,155,1),(.058,243,.46),(.107,130,.26)):
        x = metal(s.rng,f,.78,[(.65,.6,16),(1,.86,13),(2.33,.51,8),(3.96,.44,12),
            (6.51,.18,8),(9.82,.22,6),(11.3,.14,7),(14.6,.12,14)],blow=.86)
        s.add(at,x,vol,s.rng.uniform(-.25,.25),.29)
    for at in s.rng.uniform(.088,.46,15):
        f = s.rng.uniform(450,1830)
        x = metal(s.rng,f,.14,[(1,.67,33),(2.12,.28,39),(3.77,.46,27)])
        s.add(at,x,.16*np.exp(-2*at),s.rng.uniform(-.6,.6),.33)
    write("Panzer",s.render(1.38,.71,.143))


def voice(rng,t,freq,formants,breath=.16,rough=.21):
    """A pulse source, subharmonic folds, turbulent breath and throat resonators."""
    jitter = noise(rng,t,9,47)
    p = phase(freq*(1+.012*jitter+.016*np.sin(28.6*t)))
    folds = .5+.5*np.cos(p*.50) + .17*noise(rng,t,4,36)
    x = np.tanh(2.4*np.sin(p)+.81*np.sin(2*p)+.31*np.sin(3*p))
    x *= (1-rough) + folds*rough
    x += .39*np.sin(p*.5) + .17*np.sin(.243*p)
    x += breath * noise(rng,t,95,5800) * (.55+.45*folds)
    sound = np.zeros_like(t)
    for f, q, weight in formants:
        b,a = signal.iirpeak(f,q,fs=SR)
        sound += weight*normal(signal.lfilter(b,a,x))
    return np.tanh(.51*sound+.31*x)


def stag():
    s = Stage(4.31,False,884)
    rng = s.rng
    u = clock(3.27)
    f0 = shape(u,0,58,.17,97,.31,48,.46,110,.53,174,.59,150,.71,172,.83,201,
                1.03,174,1.17,189,1.26,152,1.38,167,1.55,141,1.73,123,
                1.84,75,1.96,64,2.12,47,2.29,53,2.41,91,2.57,49,2.73,43,2.87,78,3.27,43)
    f0 *= 1+.067*noise(rng,u,4,26)
    env = shape(u,0,0,.143,.46,.29,.12,.47,.86,.54,.66,.72,1,.97,.82,1.26,.91,
                1.33,.68,1.51,.94,1.86,.51,2.21,.065,2.39,.46,2.69,.06,2.87,.36,3.27,0)
    throat = voice(rng,u,f0,[(174,4,.66),(386,4.7,.94),(745,5,.80),(1080,6,.47),
                               (1730,6,.42),(2400,4,.28)],.372,.75)
    chest = voice(rng,u,f0*.512,[(86,4,.91),(164,4,.79),(440,4,.45)],.16,.65)
    cry = voice(rng,u,f0*2.024,[(343,3,.69),(663,6,.97),(1320,5,.56)],.155,.24)
    cry *= shape(u,0,0,.43,0,.72,.7,.98,1,1.41,.56,1.94,0)
    whistle = shape(u,0,220,.37,310,.69,638,.81,777,1.04,682,1.32,645,1.48,588,1.86,217)
    angle = phase(whistle*(1+.024*noise(rng,u,5,20)))
    bugle = np.sin(angle)+.52*np.sin(angle*2.017)+.16*np.sin(angle*3.018)
    bugle *= shape(u,0,0,.42,0,.69,.78,.85,1,1.23,.52,1.41,.63,1.72,0)
    drive = .84+.136*noise(rng,u,5,24)
    roar = (throat+.65*chest+.39*cry+.34*bugle)*env*drive
    s.add(.025,roar,1,0,.63)
    s.add(.387,roar,.108,-.58,.77)
    for time in (.011,2.24,2.71):
        s.add(time,gust(rng,.47,195,1260,.29),.143,.14,.27)
    s.add(.37,bronze(38,3.65,1.02,.37),.136,.16,.78)
    write("Hirsch",s.render(3.81,.68,.155))


def lizard():
    s = Stage(2.63,False,5571)
    rng = s.rng
    t = clock(1.93)
    freq = shape(t,0,51,.1,81,.22,54,.36,73,.53,127,.77,94,1.11,73,1.25,59,1.6,46,1.93,34)
    env = shape(t,0,0,.10,.53,.27,.19,.41,.76,.58,1,.88,.79,1.4,.51,1.73,.19,1.93,0)
    snarl = voice(rng,t,freq,[(93,3,.97),(260,3,.71),(547,4,.77),(1250,5,.69),
                                (2680,6,.57),(3510,6,.21)],.43,.87)
    pulse = .81+.22*np.sin(phase(freq*.24)) + .09*noise(rng,t,6,40)
    s.add(.012,snarl*env*pulse,1,0,.39)
    s.add(.18,gust(rng,1.84,245,1970,.35),.24,.23,.26)
    s.add(.43,gust(rng,1.18,62,185,.29),.43,-.14,.31)
    for at in rng.uniform(.41,1.86,29):
        s.add(at,gust(rng,rng.uniform(.021,.068),340,2880,.16),.066,rng.uniform(-.53,.53),.23)
    write("Echse",s.render(2.37,.68,.142))


def raptor():
    s = Stage(2.84,False,8771)
    rng = s.rng
    for at,pan in ((.003,-.53),(.47,.39),(1.02,-.25),(1.64,.42)):
        s.add(at,gust(rng,.398,56,186,.33),.47,pan,.23)
        for i in range(7):
            s.add(at+.036*i,gust(rng,.17,430,1680,.39),.057,pan*.89,.35)
    t = clock(1.43)
    f = shape(t,0,414,.11,636,.16,591,.24,725,.37,764,.49,702,.67,655,.9,523,1.1,373,1.43,212)
    env = shape(t,0,0,.097,.56,.18,.29,.26,.88,.4,1,.69,.79,.96,.58,1.17,.23,1.43,0)
    f *= 1+.012*np.sin(2*PI*17.9*t)+.014*noise(rng,t,6,25)
    p = phase(f)
    x = np.sin(p)+.48*np.sin(2*p+.32*np.sin(p*.51))+.33*np.sin(3.01*p)
    y = np.sin(phase(f*.491))+.28*np.sin(1.473*p)
    breath = noise(rng,t,650,3580)*(.23+.071*np.sin(p*.02))
    call = (x*.74+y*.55+breath)*env
    s.add(.138,call,.44,-.06,.53)
    s.add(.44,call,.067,.56,.69)
    write("Fluegel",s.render(2.88,.665,.125))


if __name__ == "__main__":
    for fn in (wind,bell,forge,find,crush,stag,lizard,raptor):
        if len(sys.argv)==1 or fn.__name__ in sys.argv[1:]:
            fn()
