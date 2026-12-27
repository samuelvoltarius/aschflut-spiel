from kontakt import *
netze,probe=lesen()
zahlen=defaultdict(list)
with open(HERE/'vergleich.bin','rb') as f:
    while z:=f.read(16):
        i,fern,frame,n=struct.unpack('<4i',z)
        p=np.frombuffer(f.read(n*12),'<f4').reshape(n,3)
        p=p[:,[0,2,1]]*v(1,1,-1)
        theorie=form(netze[i,fern],probe[(0,12,24)[i]][frame-1])[0]
        d=np.linalg.norm(theorie-p,axis=1)
        zahlen[i,fern].append((float(d.max()),frame,len(d)))
for k,vv in zahlen.items():
    wert,zeit,n=max(vv)
    print(k,'geprüfte Netzpunkte',sum(e[2] for e in vv),'max. Fehler',round(wert,9),'m in Bild',zeit)
    assert wert<.00002
print('Summe',sum(e[2] for vv in zahlen.values() for e in vv))
