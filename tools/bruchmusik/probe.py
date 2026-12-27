"""Reproduce the offline loop, crossfade and headroom measurements.

Run on the actual Unity inputs by default. This is separate from testing audio
on the deployed Unity player and does not change the user's audio settings.
"""
import argparse
import hashlib
import json
import math
import subprocess

import numpy as np
from scipy import signal
import soundfile as sf
from raum import BEAT, DEST, LENGTH, OUT, ROOT, SR, accumulate, clock, fade, level

MIX = np.array(((.92,0,0), (.74,.85,0), (.64,.77,.91)), dtype=np.float32)
NAMES = ("Erkundung", "Jagd", "Krone")
FX = {"Glocke":.48,"Fund":.48,"Panzer":.55,"Schmiede":.66,
      "Hirsch":.76,"Echse":.63,"Fluegel":.57}
LOOPS = {"canto0":LENGTH,"canto1":LENGTH,"canto2":LENGTH,"Wind":30}


def db(value):
    return round(20*math.log10(max(1.e-12,value)),3)


def peak(x):
    """Approximate true peak using 4x oversampling."""
    return float(np.max(np.abs(signal.resample_poly(x,4,1,axis=0))))


def require(condition, label):
    if not condition:
        raise ValueError(f"Audio check failed: {label}")


def stats(x):
    true = peak(x)
    require(true < 1 and np.isfinite(x).all(), "clipping or invalid samples")
    return {"rms_dBFS":db(level(x)), "true_peak_dBTP":db(true),
            "mono_loss_dB":db(level(x.mean(axis=1))/level(x))}


def seam(x):
    jump = float(np.max(np.abs(x[-1]-x[0])))
    diff = np.abs(np.diff(x,axis=0))
    typical = float(np.percentile(diff,95))
    require(jump <= typical, "boundary step exceeds 95th percentile of interior steps")
    edge = level(np.concatenate((x[-SR//20:], x[:SR//20])))
    require(edge > .12 * level(x), "100 ms dropout at loop boundary")
    return {"step":round(jump,6), "step_p95":round(typical,6), "edge_rms_dBFS":db(edge)}


def ffmpeg(args, data=None):
    return subprocess.check_output(["ffmpeg","-v","error","-nostdin",*args],input=data)


def decoder_test(path, x):
    # Independent decoder plus an additional Vorbis generation as an import
    # stress test. FFmpeg is not Unity's own encoder.
    output = ["-f","f32le","pipe:1"]
    pcm = ffmpeg(["-i",str(path),*output])
    direct = np.frombuffer(pcm,"<f4").reshape(-1,2)
    require(direct.shape==x.shape and np.max(np.abs(x-direct)) < .0001, str(path))
    again = ffmpeg(["-i",str(path),"-c:a","libvorbis","-q:a","8.2","-f","ogg","pipe:1"])
    decoded = np.frombuffer(ffmpeg(["-i","pipe:0",*output],again),"<f4").reshape(-1,2)
    require(x.shape==decoded.shape, "decoder frame count")
    lags = []
    for window in (slice(0,SR), slice(-SR,None)):
        lag = np.argmax(signal.correlate(x[window,0],decoded[window,0]))-SR+1
        lags.append(int(lag))
    require(lags==[0,0], "decoder sample shift")
    return dict(seam(decoded), offset_samples=lags)


def music(parts, gain):
    return sum(k*v for k,v in zip(gain,parts))*.619


def transitions(parts,wind):
    # A short visit just before the beat must be cancelled. Then request a
    # lasting hunt, a boss just after a downbeat, and a return during the wrap.
    commands = [(2.63,1),(2.93,0),(8.932,1),(15.008,2),(24.14,0)]
    beats = {math.ceil((t+.026)/BEAT)*BEAT: state for t,state in commands}
    require(beats=={3:0,9:1,15.75:2,24.75:0},"beat rounding")
    seconds = 33
    n = SR*seconds
    start = SR*72
    target = np.tile(MIX[0],(n,1))
    for t,state in beats.items():
        target[round(t*SR):] = MIX[state]
    alpha = 1-math.exp(-1.55/SR)
    gain,_ = signal.lfilter([alpha],[1,alpha-1],target,axis=0,zi=(1-alpha)*MIX[:1].astype(float))
    idx = np.arange(start,start+n)
    x = sum(part[idx%len(part)]*g[:,None] for part,g in zip(parts,gain.T))*.619
    x += wind[idx%len(wind)]*.25
    # Suspend all parts at the same sample, restore the cursor, and compare
    # the complete resumed signal instead of looking at the cut alone.
    cursor = round(23.984*SR)
    ix = np.arange(start+cursor,start+n)
    resumed = sum(part[ix%len(part)]*g[cursor:,None] for part,g in zip(parts,gain.T))*.619
    resumed += wind[ix%len(wind)]*.25
    require(np.array_equal(x[cursor:],resumed), "cursor continuity")
    minimum = min(level(y) for y in np.split(x,seconds*4))
    require(minimum>.009, "quarter second dropout")
    return x, dict(stats(x), floor_250ms_dBFS=db(minimum), cursor_delta_samples=0,
                   scheduled_seconds=list(beats), loop_boundary_s=24)


def run(staged, preview):
    directory = OUT if staged else DEST
    report = {"scope":"Offline · Unity input assets" if not staged else "Offline · staged render",
              "rate_hz":SR, "tempo_bpm":60/BEAT, "files":{}, "mix":{}}
    clips = {}
    for name in (*LOOPS,*FX):
        path = directory/("Bruch"+name+(".ogg" if name in LOOPS else ".wav"))
        x,sr = sf.read(path, dtype="float32", always_2d=True)
        require(sr==SR and x.shape[1]==2, path.name)
        values = dict(stats(x), frames=len(x), bytes=path.stat().st_size,
                      sha256=hashlib.sha256(path.read_bytes()).hexdigest())
        require(values["mono_loss_dB"] > -5.0, "mono cancellation")
        if name in LOOPS:
            require(len(x)==round(LOOPS[name]*SR), "loop length")
            values.update(seam=seam(x), second_vorbis=decoder_test(path,x))
        else:
            require(np.max(np.abs(x[[0,-1]]))<.0001, "one-shot edges")
        report["files"][path.name] = values
        clips[name]=x
        print(path.name, values["true_peak_dBTP"], "dBTP", flush=True)
    parts = [clips["canto"+str(i)] for i in range(3)]
    wind = clips["Wind"]
    # All three stems maintain the same period for the entire 8-minute cycle
    # after which the independently sized wind loop also re-enters on frame 0.
    period = math.lcm(*(len(x) for x in (*parts,wind)))
    require(period==480*SR, "common period")
    report["cycle_s"]=period/SR
    report["asset_bytes"]=sum(item["bytes"] for item in report["files"].values())
    for name, gain in zip(NAMES,MIX):
        dry = music(parts,gain)
        # Test all five offsets of the wind against the music.
        index = np.arange(len(dry))
        test = [dry+.25*wind[(index+i*len(dry))%len(wind)] for i in range(5)]
        worst = max(peak(y) for y in test)
        require(worst < .72,"wind and music reserve")
        report["mix"][name]={"default":stats(test[0]*.72), "max":stats(test[0]),
                             "worst_480s_dBTP":db(worst), "worst_480s_default_dBTP":db(worst*.72)}
        del test
    x,report["transitions"] = transitions(parts,wind)
    call_end = 0
    for t,name in ((.5,"Glocke"),(4.44,"Schmiede"),(6.76,"Fund"),(8.81,"Echse"),
                   (10.13,"Panzer"),(10.27,"Panzer"),(10.54,"Panzer"),(12.13,"Fluegel"),
                   (13.48,"Panzer"),(15.68,"Hirsch"),(17.02,"Panzer"),(17.22,"Panzer"),
                   (17.49,"Panzer"),(21.33,"Panzer"),(24.07,"Glocke"),(26.40,"Fund")):
        if name in ("Hirsch","Echse","Fluegel"):
            call_end = t + len(clips[name])/SR
        duck = .7 if name=="Panzer" and t<call_end else 1
        accumulate(x,clips[name]*(FX[name]*duck),t+.016,False)
    report["sequence_max"]=stats(x)
    report["sequence_default"]=stats(x*.72)
    if preview:
        y = x*.72*fade(clock(len(x)/SR),.24,2.38)[:,None]
        ffmpeg(["-y","-f","f32le","-ar",str(SR),"-ac","2","-i","pipe:0",
                "-c:a","libmp3lame","-b:a","176k","-metadata","title=Glockenbruch · Klangprobe",
                str(ROOT/"Glockenbruch-Klangprobe.mp3")],y.astype("<f4").tobytes())
    print(json.dumps({k:v for k,v in report.items() if k!="files"},ensure_ascii=False,indent=2))
    dest = (OUT if staged else ROOT)/"messung.json"
    dest.write_text(json.dumps(report,indent=2,ensure_ascii=False)+"\n",encoding="utf-8")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--staged",action="store_true",help="measure .render/ instead of Unity inputs")
    p.add_argument("--preview",action="store_true",help="write a short offline MP3 excerpt")
    args = p.parse_args()
    run(args.staged,args.preview)
