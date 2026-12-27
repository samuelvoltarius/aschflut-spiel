"""Plant roots for the procedural blade renderer. Pack 32 root clusters per
draw block, ordered by 4-metre square, with a conservative moving AABB."""
from stein import *
from standort import rt,factor,pathwear,pathshoulder

def wiese(site):
 y,x=np.mgrid[0:HGT.shape[0]-1,0:HGT.shape[1]-1]
 ix=(y,x)
 ids=y.astype(np.int64)*16384+x
 noise=lambda k:factor(ids,2801+k,site.key)
 # Taller, paler seed heads toward open riparian meadows. Leave a trampled
 # centre and islands of bare soil between grasses and near the kiln.
 cr=site.crown
 moisture=site.moist
 light=site.light
 wear=getattr(site,'wear',pathwear(site.trail))
 shoulder=getattr(site,'shoulder',pathshoulder(site.trail))
 rim=getattr(site,'rim',np.zeros_like(X))
 patch=getattr(site,'patch',np.zeros_like(X))
 swath=smooth(.15,.691,moisture)*smooth(.21,.76,light)*(.73+.24*site.cells)
 tall=rt(.11+.83*swath+.32*site.cells-.53*site.court-.41*site.arena-.62*site.soot-.39*cr)
 # The larger world keeps grass on gentle open ground beyond the old clearing
 # fringe, but rock faces, steep slopes and high ridges stay bare.
 cover=smooth(-6.9,-.1,CLEAR)*smooth(.891,.412,site.slope)*smooth(22.,13.,HGT)
 # Worn paths: short frayed shoulder, no tufts on the trodden corridor and a
 # low fringe around reserved gameplay points (shrines, spawns, altar).
 edge=wear*(.24+.76*smooth(-.496,.29,site.trail+.336*(site.cells-.5)))
 edge*=smooth(.2,.37,site.space)*smooth(.23,.48,HGT)*smooth(-.079,.12,site.root)
 edge*=smooth(.02,.34,site.access)*(1.-.42*shoulder)
 # Rich swards: clustered bloom, thicker tussocks at outcropping feet and thin
 # growth on the trampled shoulder. The gain lifts the total of the larger map.
 pool=rt(.62+.24*site.soil+.36*site.cells-.36*site.soot-.27*cr-.21*site.shrub)
 pool*=.77+.43*patch
 pool*=.86+.28*rim
 pool*=1.-.45*shoulder
 ok=noise(0)<rt((pool*cover*edge*1.5)[ix]*site.density)
 jx=.091+noise(1)*.818;jz=.091+noise(2)*.818
 # Interpolate from the same world triangles used for physics and cut
 # blades entirely out of foundation cells, even when a mesh overhangs.
 def sample2(arr):
  a,b,c,d=arr[:-1,:-1],arr[:-1,1:],arr[1:,:-1],arr[1:,1:]
  return np.where(jx+jz<=1,a*(1-jx-jz)+b*jx+c*jz,d*(jx+jz-1)+c*(1-jx)+b*(1-jz))
 ok&=(sample2(site.space)>.212)&(sample2(site.trail)>-.45)
 height=sample2(HGT)[ok]
 px=X[ix][ok]+jx[ok]/N;pz=Z[ix][ok]+jz[ok]/N
 sw=swath[ix][ok];co=tall[ix][ok];burn=site.soot[ix][ok];wet=moisture[ix][ok]
 tint=TINT[ix][ok]
 keep=site.access[ix][ok]
 # Accents cling to the bases of props. The gameplay corridor stays low.
 strength=np.maximum(.23,smooth(-.43,.636,site.trail[ix][ok]))*(1.-.44*site.arena[ix][ok])
 strength*=.53+.47*smooth(.0,.68,keep)
 strength*=(.62+.38*wear[ix][ok])*(1.-.32*shoulder[ix][ok])
 stem=.064+(.066+.33*co+.382*sw)*strength*(.54+.716*noise(4)[ok])*(1.+.22*patch[ix][ok])
 stalk=rt(.03+.87*sw+.21*co-.12*burn)*strength
 sh=shoulder[ix][ok]
 buff=rt(.091+.718*sw+.634*burn+.3*(noise(6)[ok]-.52)+.39*smooth(.36,.697,site.cells[ix][ok])+.18*sh)
 hue=(.36+.67*tint)*(.839-.28*cr[ix][ok]+.34*noise(7)[ok])
 hue*=.47+.53*smooth(.18,1.19,site.space[ix][ok])
 dry=rt(.32+.45*buff+.273*burn-.373*wet+.2*sh)
 rnd=noise(5)[ok]
 stride=int(np.ceil((XE-XS)/4))
 k=(np.floor((px-XS)/4)+np.floor((pz-ZS)/4)*stride).astype(int)
 order=np.lexsort((rnd,k))
 roots=np.stack([px,height-.017,-pz,stem,hue,buff,stalk,dry],axis=1).astype('<f')[order]
 split=np.r_[0,np.where(np.diff(k[order])>0)[0]+1,len(k)]
 data=[]
 for i,j in zip(split[:-1],split[1:]):
  for start in range(i,j,32):
   items=roots[start:min(j,start+32)]
   out=np.zeros((32,8),'<f')
   out[:len(items)]=items
   data.append(out)
 buf=np.asarray(data,'<f')
 dest=D/'Wiese2.gz';tmp=dest.with_name(dest.name+'.tmp')
 with gzip.GzipFile(str(tmp),'wb',mtime=0,compresslevel=5) as w:
  w.write(struct.pack('<3i',0x314d4c48,len(data),len(roots)))
  w.write(buf.tobytes())
 tmp.replace(dest)
 print('Wiese',len(roots),'tufts',len(data),'blocks',dest.stat().st_size,flush=True)
