"""Rebuild the Glockenbruch contact sounds from six small CC0 field recordings.

Run python -B laub.py --build to regenerate, or --check for the input checks.
The source IDs and credits are also listed in laub.md.
"""
import argparse
import hashlib
import io
from pathlib import Path
import urllib.request

import numpy as np
from scipy import signal
import soundfile as sf


ROOT = Path(__file__).resolve().parent
DEST = ROOT.parents[1] / "Unity/Assets/Aschflut/Resources/Audio"
SR = 32000
RECORDINGS = {
    "Wiese": ("521587_9395330", "13657d6ebcce7616163ff2aae46c8f55bf337ea92e7ce8f1d710a5b2c4a96f36"),
    "Boden": ("525269_2456299", "49ab3a307e035184303670a24fa6588fe970be572cd763628dc17bac59b056e2"),
    "Zweig": ("445788_8292592", "08d88f108d77109f8c99061019fe2ac9061b703ff02056e22e719200b326f2b8"),
    "Rabe": ("515290_9159316", "ba4bccd07fa9618779d87ab63651a37ba73b537fa9b92410375bead375624af9"),
    "See": ("119001_1609814", "14e660a49ac4b06e94806340ba504e44dc314ffd551fa9a38b12a2b85d603e32"),
    "Holz": ("354103_6544544", "561ea889f1b226d7de27a6744ec710118a7d12484611c513963def0e92ca0f0b"),
}


def field(key):
    name, digest = RECORDINGS[key]
    path = ROOT / ("laub-" + name.split("_")[0] + ".mp3")
    if path.exists():
        raw = path.read_bytes()
    else:
        url = f"https://cdn.freesound.org/previews/{name[:3]}/{name}-hq.mp3"
        request = urllib.request.Request(url, headers={"User-Agent":"AschflutSoundDesign/1.0 (CC0 audio attribution)"})
        with urllib.request.urlopen(request,timeout=20) as stream:
            raw = stream.read(500001)
    if hashlib.sha256(raw).hexdigest() != digest:
        raise ValueError(f"{key}: field recording checksum changed")
    if not path.exists():
        path.write_bytes(raw)
    x, rate = sf.read(io.BytesIO(raw),always_2d=True)
    return signal.resample_poly(x,SR,rate,axis=0)


def rms(x):
    return max(1e-10,np.sqrt(np.mean(x*x)))


def norm(x):
    return x/rms(x)


def band(x,lo,hi):
    sos=signal.butter(2,[lo,hi],fs=SR,btype="bandpass",output="sos")
    return signal.sosfilt(sos,x,axis=0)


def env(x,a,b):
    t=np.arange(len(x))/SR
    ramp=(.5-.5*np.cos(np.pi*np.minimum(1,t/a)))*(.5-.5*np.cos(np.pi*np.minimum(1,(t[-1]-t)/b)))
    return x*ramp


def cut(x,start,sec,speed=100):
    n=round(SR*start)
    sample=x[n:n+round(sec*SR*speed*.01)]
    return signal.resample_poly(sample,100,speed)[:round(sec*SR)]


def layer(x,y,at,gain):
    a=round(at*SR)
    x[a:a+len(y)]+=y[:len(x)-a]*gain


def space(x,rng,bird=False):
    # Sparse near reflections for footsteps, wider valley return for crows.
    t=np.arange(round(SR*(.91 if bird else .18)))/SR
    ir=band(rng.standard_normal(len(t)),167,3260 if bird else 5170)
    ir*=np.clip((t-(.051 if bird else .019))/.035,0,1)*np.exp(-t*(6.9 if bird else 34))
    ir*=(.33 if bird else .083)/np.linalg.norm(ir)
    for delay,weight in (((.087,.164),(.138,-.10),(.287,.109)) if bird else
                         ((.011,.092),(.023,-.067),(.041,.045))):
        ir[round(delay*SR)]+=weight
    ir[0]=1
    return signal.fftconvolve(x,ir)


def master(x,target,limit):
    wide=signal.resample_poly(norm(x)*target,4,1,axis=0,padtype="wrap")
    wide/=np.power(1+(np.abs(wide)/limit)**4,.25)
    return signal.resample_poly(wide,1,4,axis=0,padtype="wrap")


def shore(water):
    # Crossfade the end of one swell into the head of the next. A second,
    # quieter reflection on the other side keeps the bank wide in headphones.
    period,overlap=round(SR*10.83),round(SR*1.04)
    x=band(water[round(.72*SR):],92,8100)
    x=x[:period+overlap]
    theta=np.linspace(0,np.pi/2,overlap)[:,None]
    x[:overlap]=np.sin(theta)*x[:overlap]+np.cos(theta)*x[period:]
    x=x[:period].copy()
    x+=.33*np.roll(x[:,::-1],round(SR*3.976),axis=0)
    x=master(x,.078,.515)
    # Pick a quiet derivative inside a continuous portion of the water.
    d=np.max(np.abs(np.diff(x,axis=0)),axis=1)
    return np.roll(x,-(SR+1+np.argmin(d[SR:SR*2])),axis=0)


def build():
    rng=np.random.default_rng(907239)
    src={k:field(k) for k in RECORDINGS}
    out={"See":shore(src["See"])}
    x={k:v.mean(1) for k,v in src.items()}
    rustle=band(x["Zweig"],299,11400)
    thin=band(x["Holz"],324,9770)
    meadow=band(x["Wiese"],90,8400)
    litter=band(x["Boden"],275,10030)
    boot=[]
    for i,at in enumerate((.103,.805,1.485,2.273,3.052,3.798)):
        y=cut(meadow,at-.024,.354)
        # Soften the boot sole and follow with a different swish of grass.
        y=y*.70+band(y,320,4790)*.17
        y=norm(env(y,.008,.113))
        boot.append(y)
        at2=(6.25,8.86,7.36,9.12,10.43,6.99)[i]
        blades=cut(rustle,at2,.238,95+i)
        z=np.zeros(round(.411*SR))
        layer(z,y,.002,.83)
        layer(z,norm(env(band(blades,287,5780),.049,.101)),.028,.324)
        out["Wiese"+str(i)]=master(space(z,rng),.068,.514)

    for i,at in enumerate((.746,1.325,1.912,2.486,3.171,3.738)):
        y=norm(env(cut(litter,at,.389,96+i),.026,.108))
        z=np.zeros(round(.482*SR))
        layer(z,boot[(i+2)%6],.004,.59)
        layer(z,y,.004,.77)
        chip=cut(thin,(.51,1.85,1.53,2.19,1.315,.67)[i],.119,89+i)
        layer(z,norm(env(chip,.007,.041)),.042+.023*(i%4),.266)
        out["Boden"+str(i)]=master(space(z,rng),.078,.524)

    for i,at in enumerate((6.01,7.36,8.824,10.153,9.418)):
        # Several irregular friction bursts follow the displaced branch back
        # through rest. Each return is shorter and quieter than the last.
        y=np.zeros(round(.855*SR))
        scale=(1,.87,.94,1.085,.893)[i]
        for n,(delay,duration,weight) in enumerate(((0,.278,1),(.198,.255,.68),(.385,.22,.346),(.556,.182,.155))):
            part=cut(rustle,at+n*.112,duration*scale,86+i*3+n*4)
            part=env(band(part,260,7760),.032 if n==0 else .058,duration*.43)
            layer(y,norm(part),delay*scale,weight)
        for n,t0 in enumerate(((1.795,.666),(2.21,1.539),(.614,2.11),(1.282,.5),(1.50,1.87))[i]):
            wood=band(cut(thin,t0,.145,69+3*i),250,6200)
            layer(y,norm(env(wood,.008,.072)),(.042+n*.176)*scale,.381 if n==0 else .211)
        # Return through a lower register of the same captured branch.
        push=band(cut(rustle,at-.08,.336,72),147,1280)
        layer(y,norm(env(push,.076,.148)),.026,.43)
        out["Zweig"+str(i)]=master(space(y,rng),.074,.566)

    for i,(start,dur,speed) in enumerate(((.048,.605,89),(2.202,1.413,94),(7.617,.628,87),(1.062,.653,93))):
        call=signal.resample_poly(x["Rabe"][round(start*SR):round((start+dur)*SR)],100,speed)
        call=env(band(call,287,3890),.044,.125)
        out["Rabe"+str(i)]=master(space(call,rng,True),.079,.545)

    # A wet sole retains the low impact but mutes most brittle high transients.
    for i in range(3):
        y=np.zeros(round(.46*SR))
        layer(y,norm(band(boot[2*i+1],103,2840)),.005,.63)
        drop=cut(x["See"],(1.7,3.27,8.48)[i],.236,117)
        layer(y,norm(env(band(drop,626,5730),.03,.115)),.034,.391)
        layer(y,norm(env(cut(rustle,6.1+i,.261,88),.045,.074)),.042,.483)
        out["Tau"+str(i)]=master(space(y,rng),.075,.502)
    return out


def check(clips):
    assert len(clips)==25
    total=0
    peak=0
    for name,y in clips.items():
        assert np.isfinite(y).all()
        assert (y.ndim==2 and y.shape[1]==2) if name=="See" else y.ndim==1
        actual=np.max(np.abs(signal.resample_poly(y,4,1,axis=0)))
        assert actual<.82 and .048<rms(y)<.103,(name,actual,rms(y))
        if name=="See":
            assert np.max(np.abs(y[0]-y[-1]))<.001
            assert rms(y[:SR//10])>.018 and rms(y[-SR//10:])>.018
        else:
            assert max(abs(y[0]),abs(y[-1]))<.0002
        peak=max(peak,actual)
        total+=y.size*2+44
    print(len(clips),"clips,",total,"bytes, highest true peak %.2f dBTP"%(20*np.log10(peak)))


def delivered():
    out={}
    for path in sorted(DEST.glob("Laub*.wav")):
        x,rate=sf.read(path)
        assert rate==SR
        out[path.stem[4:]]=x
    return out


def preview():
    """Illustrative stereo walk using the delivered samples and the local score."""
    duration=18
    frames=duration*SR
    t=np.arange(frames)/SR
    clips=delivered()
    def music(name):
        x,sr=sf.read(DEST/(name+".ogg"),frames=frames)
        assert sr==SR
        return x
    mix=.72*(music("Bruchcanto0")*.92*.619+music("BruchWind")*.25)
    mix*=np.interp(t,[0,3.8,6.8,14.,17.],[.38,.38,.84,.83,.49])[:,None]
    def spot(key,at,gain,pan,speed):
        x=signal.resample_poly(clips[key],100,speed)
        body=np.column_stack(((1-pan)**.5*x,(1+pan)**.5*x))
        layer(mix,body,at,.72*gain)
    spot("Rabe0",.417,.075,-.53,97)
    for i,at in enumerate((.9,1.31,1.77,2.18,2.59,3.04)):
        spot("Wiese"+str(i),at,.159,-.13+.037*i,97+3*(i%3))
    for i,at in enumerate((3.49,3.89,4.32,4.78,5.27,5.75)):
        spot("Boden"+str(i),at,.159,.05+.08*(i%2),94+(i*3)%11)
    for i,at in enumerate((5.81,6.96,8.52,10.03)):
        spot("Zweig"+str(i),at,.179,(-.53,.39,.61,-.32)[i],92+3*i)
    spot("Rabe1",9.29,.072,.46,94)
    shore=clips["See"][:8*SR]
    mix[10*SR:]+=shore*np.interp(t[10*SR:],[10,12.6,14.4,18],[0,.075,.105,.116])[:,None]
    for i,at in enumerate((11.78,12.39,12.89,13.4,13.94,14.48)):
        spot("Tau"+str(i%3),at,.152,.09*(i%2),95+i%4)
    mix*=env(np.ones(frames),.16,1.51)[:,None]
    top=np.max(np.abs(signal.resample_poly(mix,4,1,axis=0)))
    assert top<.95
    print("Scene before preview gain, %.2f dBTP"%(20*np.log10(top)))
    sf.write(ROOT/"laub-hoerprobe.mp3",mix*.76/top,SR,format="MP3")


if __name__=="__main__":
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--build",action="store_true",help="verify the original recordings and write the contact WAVs")
    p.add_argument("--check",action="store_true",help="test the installed WAV files")
    p.add_argument("--preview",action="store_true",help="render an illustrative offline walk")
    args=p.parse_args()
    if args.build:
        clips=build()
        check(clips)
        for name,y in clips.items():
            path=DEST/("Laub"+name+".wav")
            data=io.BytesIO()
            sf.write(data,y,SR,subtype="PCM_16",format="WAV")
            if not path.exists() or path.read_bytes()!=data.getvalue():
                path.write_bytes(data.getvalue())
    if args.check or args.build:
        check(delivered())
    if args.preview:
        preview()
