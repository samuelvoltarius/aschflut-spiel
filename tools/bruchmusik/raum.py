"""Offline renderer shared by the Glockenbruch score, world beds and one-shots."""
from fractions import Fraction
from functools import lru_cache
import re
import subprocess
import numpy as np
from scipy import signal, ndimage
import soundfile as sf
from samples import CACHE, INDEX, ROOT

SR = 32_000
BEAT = .75
LENGTH = 32 * 4 * BEAT
OUT = ROOT / ".render"
DEST = ROOT.parents[1] / "Unity/Assets/Aschflut/Resources/Audio"
PI = np.pi


def clock(sec):
    return np.arange(round(sec * SR), dtype=np.float64) / SR


def hz(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def level(x):
    return max(1e-8, np.sqrt(np.mean(np.square(x), dtype=np.float64)))


def fade(t, attack, release):
    return (.5 - .5 * np.cos(PI * np.minimum(1, t / attack))) * (
        .5 - .5 * np.cos(PI * np.minimum(1, (t[-1] - t) / release)))


def band(x, lo=0, hi=0, order=2, cyclic=False):
    """Prime the IIR from the previous period for a phase-continuous loop."""
    for cutoff, kind in ((lo, "high"), (hi, "low")):
        if cutoff:
            sos = signal.butter(order, cutoff, btype=kind, fs=SR, output="sos")
            warm = min(SR, len(x)) if cyclic else 0
            x = signal.sosfilt(sos, np.concatenate((x[-warm:], x)) if warm else x, axis=0)[warm:]
    return x.astype(np.float32)


def position(x, pan, width=.74):
    if x.ndim == 1:
        mid, side = x, 0
    else:
        mid = (x[:, 0] + x[:, -1]) * .5
        side = (x[:, 0] - x[:, -1]) * (.5 * width)
    return np.column_stack(((mid + side) * (1 - pan)**.5, (mid - side) * (1 + pan)**.5))


def accumulate(track, clip, seconds, loop):
    i = round(seconds * SR)
    if loop:
        i %= len(track)
        if i + len(clip) > len(track):
            track[i:] += clip[:len(track)-i]
            track[:len(clip)+i-len(track)] += clip[len(track)-i:]
            return
    begin, end = max(0, i), min(len(track), i + len(clip))
    if end > begin:
        track[begin:end] += clip[begin-i:end-i]


def valley(x, decay, loop, seed):
    """Alpine reflections, early stereo returns and a diffuse, darkening tail."""
    rng = np.random.default_rng(seed)
    t = clock(decay * 1.18)
    result = np.zeros_like(x)
    mid = band(x.mean(axis=1), 100, 8000, cyclic=loop)
    # Keep a coherent centre in the low reflections and independent upper tails.
    air = rng.standard_normal(len(t))
    for channel in range(2):
        source = .53 * mid + .47 * band(x[:, channel], 130, 6300, cyclic=loop)
        diffuse = .41 * air + .91 * rng.standard_normal(len(t))
        ir = np.zeros_like(t)
        for lo, hi, rt, weight in ((135,860,1.05,.86), (860,2500,.77,.71), (2450,6700,.46,.54)):
            ir += weight * band(diffuse, lo, hi) * np.exp(-6.908 * t / (decay * rt))
        ir *= np.clip((t - .042) / .084, 0, 1)
        ir /= np.linalg.norm(ir)
        for j, (delay, weight) in enumerate(((.027,.34), (.052,.32), (.099,-.22), (.162,.24),
                                             (.246,.16), (.399,-.12), (.536,.085))):
            d = delay + (-1)**(j + channel) * .0049 + rng.uniform(-.002, .002)
            ir[round(SR * d)] += weight
        y = signal.oaconvolve(source, ir.astype(np.float32))
        result[:, channel] = y[:len(x)]
        if loop:
            result[:len(y)-len(x), channel] += y[len(x):]
    return result


class Stage:
    def __init__(self, sec=LENGTH, loop=True, seed=13):
        self.mix = np.zeros((round(sec * SR), 2), dtype=np.float32)
        self.send = np.zeros_like(self.mix)
        self.loop = loop
        self.rng = np.random.default_rng(seed)

    def add(self, seconds, clip, gain=1, pan=0, space=.4, width=.74):
        stereo = position(clip, pan, width) * gain
        accumulate(self.mix, stereo, seconds, self.loop)
        if space > 0:
            accumulate(self.send, stereo * space, seconds, self.loop)

    def render(self, decay=3.65, peak=.67, rms=.135, lo=32):
        data = self.mix + valley(self.send, decay, self.loop, 2861)
        data = band(data, lo, 13700, cyclic=self.loop)
        if self.loop:
            # Linked, gentle gain riding. The moving window also wraps at the bar line.
            env = ndimage.uniform_filter1d(np.mean(data ** 2, axis=1), round(1.65 * SR), mode="wrap")
            data *= np.clip((np.maximum(env, 1e-9) / level(data)**2)**(-.145), .76, 1.31)[:, None]
            data *= rms / level(data)
        else:
            data *= fade(clock(len(data)/SR), .002, min(.46, len(data) / SR * .27))[:, None]
            data *= min(rms / level(data), .91 / np.max(np.abs(data)))
        # Smooth soft knee well above the playing level. Preserve the stereo image.
        maximum = np.max(np.abs(data), axis=1, keepdims=True)
        data /= np.power(1 + (maximum / peak)**6, 1 / 6)
        return data


def write(name, data, loop=False):
    if not np.isfinite(data).all() or np.max(np.abs(data)) >= 1:
        raise ValueError(f"{name} has invalid samples")
    OUT.mkdir(exist_ok=True)
    path = OUT / ("Bruch" + name + (".ogg" if loop else ".wav"))
    if loop:
        # Use the same libvorbis path as the original canto tracks. This also
        # avoids large Ogg writes on libsndfile's limited Windows stack.
        subprocess.run(["ffmpeg","-v","error","-nostdin","-y","-f","f32le","-ar",str(SR),
                        "-ac","2","-i","pipe:0","-c:a","libvorbis","-q:a","5.5",str(path)],
                       input=data.astype("<f4").tobytes(), check=True)
    else:
        sf.write(path, data, SR, subtype="PCM_16")
    print(path.name, "RMS %.2f dB; peak %.2f dB" %
          (20*np.log10(level(data)), 20*np.log10(np.max(np.abs(data)))), flush=True)


def note(name):
    # This edition labels the harp with scientific pitch, other sections one octave lower.
    m = re.search(r"_([A-G])(#?)(\d)_", name)
    pitch = {"C":0, "D":2, "E":4, "F":5, "G":7, "A":9, "B":11}[m[1]] + bool(m[2])
    return 12*(int(m[3]) + (1 if name.startswith("KSHarp") else 2)) + pitch


VOICES = {
    "bass":"BKCtbss_SusNV", "cello":"susvib_", "viola":"ViolaEns_susvib",
    "violin":"VlnEns_susVib", "horn":"MOHorn_sus", "flute":"LDFlute_susNV",
    "harp":"KSHarp", "short":"spic_", "highshort":"Violas_spic",
    "shakebow":"Violas_trem", "highbow":"VlnEns_Trem",
}
MAP = {v: [(note(k), k) for k in INDEX if k.startswith(prefix)] for v, prefix in VOICES.items()}
MAP["call"] = [(n,k) for n,k in MAP["horn"] if "_v3_" in k]
MAP["horn"] = [(n,k) for n,k in MAP["horn"] if "_v2_" in k]


@lru_cache(maxsize=32)
def source(name):
    x, rate = sf.read(CACHE / (name + ".wav"), always_2d=True, dtype="float32")
    return x, rate


def tune(name, shift, length, offset=0):
    data, rate = source(name)
    frac = Fraction((SR/rate)*2**(-shift/12)).limit_denominator(480)
    start = round(offset*rate)
    data = data[start:start+round(length*SR / float(frac)) + 48]
    return signal.resample_poly(data, frac.numerator, frac.denominator, axis=0)[:round(length*SR)]


def align(sample, threshold=.12):
    """Measure the first attack inside each round-robin take."""
    step = SR//400
    meter = np.sqrt((sample[:len(sample)//step*step]**2).reshape(-1,step*2).mean(axis=1))
    return int(np.argmax(meter > threshold * meter.max())) * step / SR


def bronze(key, sec=6, crack=1., soft=.5, seed=27):
    """Split modes for the broken bell, each with a different beating rate."""
    rng = np.random.default_rng(seed)
    t = clock(sec)
    f = hz(key)
    x = np.zeros_like(t)
    for ratio, amp, rate in ((.502,.39,.39), (1,1,.48), (1.193,.31,.72), (1.498,.30,.57),
                             (2.008,.51,.73), (2.632,.18,1.24), (2.985,.18,1.17),
                             (3.984,.21,1.39), (4.208,.12,1.66), (5.46,.13,1.82),
                             (6.15,.095,2.48), (7.94,.08,4.2), (10.03,.044,5.6)):
        if ratio*f > SR*.43:
            continue
        mode = 2*PI*f*ratio*t + rng.uniform(0, 2*PI)
        twin = mode + 2*PI*t * rng.uniform(.72, 1.83) * crack * ratio**.48
        x += amp * (np.sin(mode) + .61*np.sin(twin)) * np.exp(-t*rate) / (1 + soft*ratio**1.5)
    x += .23 * band(rng.standard_normal(len(t)), 350, 5600) * np.exp(-t*69)
    x *= fade(t, .003 + soft*.009, min(sec*.3,.94))
    return (x / level(x[:SR//4])).astype(np.float32)


class Orchestra(Stage):
    def play(self, voice, beat, key, beats, gain, pan, space=.52, rise=.16, tail=.38,
             width=.76, shade=7400, cents=0):
        rng = self.rng
        at = BEAT * beat + rng.normal(0, .009)
        dur = BEAT * beats
        samples = MAP[voice]
        root = min(samples, key=lambda nk: abs(key-nk[0]))[0]
        names = [name for n,name in samples if n == root]
        name = rng.choice(names)
        # Natural short bow attack plus up/down-bow alternations.
        shift = key-root + rng.uniform(-.031, .031) + cents*.01
        if voice in ("short", "highshort", "harp"):
            harp = voice == "harp"
            sample = tune(name, shift + (.057 if harp else 0), dur + tail)
            sample = band(sample, 44, shade)
            t = clock(len(sample)/SR)
            offset = align(sample, .36 if not harp else .13)
            at -= offset
            env = fade(t, .002, tail)
            sample /= level(sample[:round(SR*(.33 if harp else .2))])
        else:
            # Start sustained lines on different bow strokes. Keep real breath attacks on winds.
            wind = voice in ("horn", "call", "flute")
            offset = 0 if wind else rng.uniform(.91,2.12)
            lead = .07 if wind else rise*.34
            sample = tune(name, shift, dur + tail + lead, offset)
            sample = band(sample, 31, shade)
            t = clock(len(sample)/SR)
            at -= lead
            env = fade(t, min(dur*.65,rise), tail)
            arch = np.maximum(0, np.sin(PI * t/t[-1])) ** 1.25
            env *= (.69 + .39 * arch) * (1 + rng.uniform(-.14,.14) * (2*t/t[-1]-1))
            sample /= level(sample)
        sample *= env[:,None]
        self.add(at, sample, gain*rng.uniform(.94,1.058), pan, space, width)

    def hit(self, beat, key, gain, pan=0, pitch=0, space=.34, hi=8150):
        rpm = self.rng.uniform(-.29,.29)
        name = self.rng.choice(key if isinstance(key, tuple) else (key,))
        sample = tune(name, pitch+rpm, 4)
        sample = band(sample, 670 if name.startswith("shake") else 32, hi)
        at = beat * BEAT - align(sample, .1) + self.rng.normal(0,.009)
        t = clock(len(sample)/SR)
        sample *= fade(t, .0008, min(.22,len(t)/SR*.26))[:,None]
        sample /= level(sample[:int((align(sample)+.14)*SR)])
        self.add(at, sample, gain*self.rng.uniform(.918,1.067), pan, space, .68)
