"""Weltzellen aus dem unabhängigen Unity-Export. Die Grobdaten dienen nur der Planung."""
from __future__ import annotations
from pathlib import Path
from collections import OrderedDict
import hashlib, json, math, struct, zipfile

SEED=63533777
GRENZEN=(-10000,-10000,10000,10000)
BASIS={"kern05.bin":832*832*3,"kern05_weg.bin":832*832//8,"kern05_bauverbot.bin":832*832//8,
       "grob10.bin":2000*2000*6}
GROB=struct.Struct("<hBBBB")
HOEHE=struct.Struct("<h")
KACHELSPEICHER=12*1024*1024

def ziel(z,hinweis):
    if not z:raise ValueError("Weltraster "+hinweis)

def zelle(x,z):
    return math.isfinite(x) and math.isfinite(z) and -10000<=x<10000 and -10000<=z<10000

def gebiet(x,z):
    # Dieselben halboffenen Grenzen wie Land.index und die 256-m-Außenkacheln.
    if not zelle(x,z):return None
    if -208.<=x<208. and -240.<=z<176.:return "kern"
    return f"{math.floor((x+10000)/256)}:{math.floor((z+10000)/256)}"


def bit(b,i,versatz=0):
    return (b[versatz+(i>>3)]>>(i&7))&1

class Weltraster:
    """Nur durch die lokale Bauprüfung freigegebene Umgebungsdaten öffnen."""
    def __init__(self,datei=None):
        self.pfad=Path(datei or Path(__file__).with_name("welt.zip"))
        self.puffer=OrderedDict()
        self.bytes=0
        with zipfile.ZipFile(self.pfad) as f:
            ziel(f.getinfo("index.json").file_size<4_194_304,"zu umfangreich")
            meta=json.loads(f.read("index.json"))
            ziel((meta["version"],meta["seed"],tuple(meta["bounds"]))==(1,SEED,GRENZEN),"falsche Karte")
            self.probe=meta.get("probe") is not False
            self.quelle=meta["quelle"]
            self.routen=meta.get("routen",{})
            for name,p in self.routen.items():
                ziel(isinstance(name,str) and 2<=len(p)<=8192 and all(len(q)==2 and zelle(*q) for q in p),"Route")
            self.index=meta["daten"]
            ziel(len(f.infolist())==1+len(self.index) and set(f.namelist())==set(self.index)|{"index.json"},"doppelt oder unvollständig")
            self.seiten=set()
            for name,(s,h) in self.index.items():
                ziel(f.getinfo(name).file_size==s and 0<s<=24_000_000 and len(h)==64,"Dateilänge")
                if name in BASIS:ziel(BASIS[name]==s,"unbekanntes Grundformat")
                else:
                    art,ix,iz=name[:-4].split("_")
                    ziel(art in ("k2","k05") and name.endswith(".bin") and 0<=int(ix)<79 and 0<=int(iz)<79,"Kachelformat")
                    ziel(s==(40960 if art=="k2" else 851968),"Kachelgröße")
                    self.seiten.add((art,int(ix),int(iz)))
            ziel(BASIS.keys()<=self.index.keys(),"fehlende Grunddaten")
            self.kern=self.lies(f,"kern05.bin")
            self.weg=self.lies(f,"kern05_weg.bin")
            self.bau=self.lies(f,"kern05_bauverbot.bin")
            self.umwelt=self.lies(f,"grob10.bin")

    def lies(self,f,name):
        b=f.read(name)
        ziel(hashlib.sha256(b).hexdigest()==self.index[name][1],"Inkonsistenz bei "+name)
        return b

    def seite(self,key):
        if key in self.puffer:
            self.puffer.move_to_end(key)
            return self.puffer[key]
        if key not in self.seiten:return None
        name="%s_%d_%d.bin"%key
        with zipfile.ZipFile(self.pfad)as f:
            b=self.lies(f,name)
        while self.puffer and self.bytes+len(b)>KACHELSPEICHER:
            self.bytes-=len(self.puffer.popitem(last=False)[1])
        self.puffer[key]=b
        self.bytes+=len(b)
        return b

    def planung(self,x,z):
        if not zelle(x,z):return None
        j=math.floor((x+10000)*.1);k=math.floor((z+10000)*.1)
        if j>=2000 or k>=2000:return None
        h,t,ff,l,s=GROB.unpack_from(self.umwelt,(k*2000+j)*6)
        return {"hoehe":h*.1,"tiefe":t*.1,"feuchte":(ff&15)/15.,"fels":(ff>>4)/15.,
                "licht":l/255.,"neigung":s*.01}

    def bausperre(self,i):
        return bool(bit(self.weg,i//3) or bit(self.bau,i//3))

    def draussen(self,x,z):
        # Gemessene freie Zellen, Wasser, reservierte Routen und ungemessene
        # Zellen unterscheiden. Kein Ersatz durch Welthöhen oder Biome.
        if not zelle(x,z):return None
        j=math.floor((x+10000)*2);k=math.floor((z+10000)*2)
        if j>=40000 or k>=40000:return None
        ix=j>>9;iz=k>>9;j&=511;k&=511
        if ("k05",ix,iz) in self.seiten:
            seite=self.seite(("k05",ix,iz))
            i=k*512+j
            flag=seite[3*i]
            if flag&128:
                code=2 if flag&8 else 3 if flag&4 else 1 if flag&1 else 2
                return code,HOEHE.unpack_from(seite,3*i+1)[0]*.01,bit(seite,i,786432),bit(seite,i,819200),.5,bool(flag&2)
        seite=self.seite(("k2",ix,iz))
        if seite is None:return None
        i=(k>>2)*128+(j>>2)
        code=(seite[i>>2]>>((i&3)*2))&3
        if not code:return None
        return code,HOEHE.unpack_from(seite,8192+i*2)[0]*.1,bit(seite,i,4096),bit(seite,i,6144),2.,False
