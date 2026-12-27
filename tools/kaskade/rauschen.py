"""Two different lengths for the distant fall and the close wash. All output stays here."""
from pathlib import Path
import io
import hashlib
import urllib.request
import numpy as np
from scipy import signal
import soundfile as sf

ROOT=Path(__file__).parent
SR=32000
RAW={
    348825:(2792951,"6d3672c76354ea24ddd5dc20e928388c4953b74ba744333f5deb24046b71abd6"),
    770482:(13230621,"823d70787367e1e618856e321b48a4dbb11014b180650d923bb2fb5c540405c2"),
}


def recording(id):
    key,sha=RAW[id]
    file=ROOT/f"{id}.mp3"
    if not file.exists():
        url=f"https://cdn.freesound.org/previews/{id//1000}/{id}_{key}-hq.mp3"
        data=urllib.request.urlopen(urllib.request.Request(url,headers={"User-Agent":"Mozilla/5.0"}),timeout=15).read()
        assert hashlib.sha256(data).hexdigest()==sha
        file.write_bytes(data)
    assert hashlib.sha256(file.read_bytes()).hexdigest()==sha
    x,sr=sf.read(file)
    return signal.resample_poly(x,SR,sr,axis=0)


def rms(x):
    return np.sqrt(np.mean(x*x))


def norm(x):
    return x/rms(x)


def band(x,low,high):
    b=signal.butter(3,(low,high),fs=SR,output="sos",btype="bandpass")
    return signal.sosfiltfilt(b,x)


def seamless(x,sec,offset,fade=1.81):
    n=round(SR*sec)
    k=round(SR*fade)
    z=x[round(SR*offset):round(SR*offset)+n+k]
    assert len(z)==n+k
    # sqrt-Hann crossfade, rotate to put the codec boundary inside the recording.
    t=np.linspace(0,np.pi/2,k)
    y=z[:n].copy()
    y[:k]=np.cos(t)*z[n:]+np.sin(t)*y[:k]
    i=np.argmin(np.abs(y[n//3:n//2+1]-np.roll(y,1)[n//3:n//2+1]))+n//3
    return np.roll(y,-i)


def make():
    a=recording(348825)
    b=recording(770482)
    slow=signal.resample_poly(a[:,0]*.63+a[:,1]*.37,100,81)
    low=signal.resample_poly(a[:,1]-.34*a[:,0],100,53)
    transient=signal.resample_poly(b[:,0],100,76)
    # The low components feed the valley and survive the distance filter.
    boom=norm(seamless(band(slow,66,6480),16.763,1.198))
    rumble=norm(seamless(band(low,54,409),16.763,3.718))
    hush=norm(seamless(band(transient,226,3572),16.763,.61))
    murmur=.705*boom+.73*rumble+.226*hush
    # The second source has all the small irregular changes in the stream.
    high=norm(seamless(band(b[:,1]+b[:,0]*.23,91,9930),12.973,.74))
    waves=norm(seamless(band(transient,239,5361),12.973,2.911))
    lap=norm(seamless(band(a[:,1],661,10640),12.973,1.16))
    wash=high+.412*waves+.23*lap
    return {"Tosend":norm(murmur)*.095,"Kiesel":norm(wash)*.067}


def encode(y):
    raw=io.BytesIO()
    sf.write(raw,y,SR,format="OGG",subtype="VORBIS",compression_level=.365)
    return raw.getvalue()


def pruefen(file):
    x,sr=sf.read(file)
    assert sr==SR and x.ndim==1 and np.isfinite(x).all()
    peak=np.max(abs(signal.resample_poly(x,4,1)))
    seam=abs(x[0]-x[-1])/rms(np.diff(x))
    drift=20*np.log10(rms(x[:SR//4])/rms(x[-SR//4:]))
    print(file.name,len(x),'frames',file.stat().st_size,"B, %.2f dBTP, %.2f dB rms, seam %.2fx, drift %.2f dB"%
          (20*np.log10(peak),20*np.log10(rms(x)),seam,drift))
    assert peak<.8 and .056<rms(x)<.103 and seam<2.8 and abs(drift)<2


def render():
    for key,y in make().items():
        file=ROOT/("Kaskade"+key+".ogg")
        data=encode(y)
        if not file.exists() or not np.array_equal(sf.read(io.BytesIO(data))[0],sf.read(file)[0]):
            file.write_bytes(data)
        pruefen(file)


if __name__=="__main__":
    import threading
    import concurrent.futures
    # libvorbis needs more stack than a Windows Python main thread provides.
    threading.stack_size(8*1024*1024)
    with concurrent.futures.ThreadPoolExecutor(1) as pool:
        pool.submit(render).result()
