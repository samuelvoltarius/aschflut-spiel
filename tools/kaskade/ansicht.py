"""Offscreen material check for Windows. No Unity, no player, no writes to the game.
Uses the actual waterfall passes. Stub lighting, granite and a clear sky show intersections.
"""
import base64, io, json
from hlsl import *
import numpy as np
from PIL import Image
import werk
import fall
from stein import triang,unit,transform,blob,geos,X,Z,HGT,CLEAR,D,Rotation


def floats(*args):return (F*len(args))(*args)
def uints(*args):return (U*len(args))(*args)
def require(hr):
    if hr<0:raise RuntimeError('D3D11 error 0x%08x'%(hr & 0xFFFFFFFF))
def addr(obj):return ref(obj)
def value(a):return a.ctypes.data
class Data(c.Structure):
    _fields_=[('ptr',P),('row',U),('slice',U)]
class Element(c.Structure):
    _fields_=[('sem',c.c_char_p),('idx',U),('fmt',U),('slot',U),('off',U),('cls',U),('step',U)]
class Renderer:
    def __init__(self,width=960,height=540):
        self.w,self.h=width,height
        fn=c.WinDLL("d3d11.dll").D3D11CreateDevice
        fn.argtypes=(P,U,P,U,P,U,U,P,P,P);fn.restype=I
        self.dev=P();self.ctx=P()
        require(fn(None,1,None,0,None,0,7,ref(self.dev),None,ref(self.ctx)))
        self.objects=[self.dev,self.ctx]
        self.rt=self.tex(width,height,10,32)
        self.rtv=self.create(9,(P,self.rt),(P,None))
        self.z=self.tex(width,height,40,64)
        self.dsv=self.create(10,(P,self.z),(P,None))
        self.cp=self.tex(width,height,10,0,cpu=True)
        self.ctx_call(33,(U,1),(P,ref(self.rtv)),(P,self.dsv))
        self.ctx_call(44,(U,1),(P,floats(0,0,width,height,0,1)))
        self.rs=self.create(22,(P,uints(3,1,0,0,0,0,1,0,0,0)))
        self.ctx_call(43,(P,self.rs))
        self.ctx_call(24,(U,4))
        smp=uints(0x55,1,1,1,0,4,1,0,0,0,0,0,0x7f7fffff)
        self.sampler=self.create(23,(P,smp))
        self.ctx_call(10,(U,0),(U,1),(P,ref(self.sampler)))
        self.states=[]
        for alpha in (0,1):
            blend=uints(0,0,*([alpha,2,6 if alpha else 1,1,2,6 if alpha else 1,1,15]*8))
            zstate=uints(1,1-alpha,4,0,0xffff,1,1,1,8,1,1,1,8)
            self.states.append((self.create(20,(P,blend)),self.create(21,(P,zstate))))
    def create(self,i,*args):
        p=P();require(call(self.dev,i,I,*args,(P,ref(p))))
        self.objects.append(p)
        return p
    def ctx_call(self,i,*args):
        return call(self.ctx,i,None,*args)
    def tex(self,w,h,format,flags,cpu=False,source=None):
        dims=uints(w,h,1 if source is None else 0,1,format,1,0,3 if cpu else 0,flags,
                   0x20000 if cpu else 0,1 if source is not None else 0)
        tex=self.create(5,(P,dims),(P,None))
        if source is not None:
            self.ctx_call(48,(P,tex),(U,0),(P,None),(P,value(source)),(U,w*4),(U,w*h*4))
            srv=self.create(7,(P,tex),(P,None))
            self.ctx_call(54,(P,srv))
            return srv
        return tex
    def buf(self,data,flags):
        a=np.ascontiguousarray(data)
        desc=uints(a.nbytes,1,flags,0,0,0)
        info=Data(value(a),0,0)
        return self.create(3,(P,desc),(P,ref(info)))
    def clear(self):
        self.ctx_call(50,(P,self.rtv),(P,floats(.27,.406,.565,1)))
        self.ctx_call(53,(P,self.dsv),(U,1),(F,1.),(U,0))
    def scene(self,eye,target,fov,t=4.4,rain=0,snow=0):
        self.clear()
        fw=unit(np.array(target)-eye)
        right=unit(np.cross([0,1,0],fw))
        up=np.cross(fw,right)
        view=np.eye(4)
        view[:3,:3]=np.vstack([right,up,-fw])
        view[:3,3]=-view[:3,:3]@eye
        scale=1/np.tan(fov*np.pi/360)
        proj=np.array([[scale*self.h/self.w,0,0,0],[0,scale,0,0],[0,0,-1.00013,-.046],[0,0,-1,0]])
        data=np.r_[view.ravel(),(proj@view).ravel(),eye,rain,t,rain,snow,rain,.946,.326,3+rain*2,t]
        cbuf=self.buf(data.astype('f4'),4)
        for stage in (7,16):self.ctx_call(stage,(U,0),(U,1),(P,ref(cbuf)))
    def shaders(self,code):
        vs=compile_source(code,'vs','vs_5_0')
        ps=compile_source(code,'ps','ps_5_0')
        def shader(slot,bytes):
            return self.create(slot,(c.c_char_p,bytes),(Sz,len(bytes)),(P,None))
        layout=(Element*4)(Element(b'POSITION',0,6,0,0,0,0),Element(b'NORMAL',0,6,0,12,0,0),
                           Element(b'TEXCOORD',0,2,0,24,0,0),Element(b'TEXCOORD',1,2,0,40,0,0))
        fmt=self.create(11,(P,layout),(U,len(layout)),(c.c_char_p,vs),(Sz,len(vs)))
        return shader(12,vs),shader(15,ps),fmt
    def primitive(self,shader,srv,alpha,v,ix):
        vs,ps,fmt=shader
        vb=self.buf(v.astype('f4'),1)
        ib=self.buf(ix.astype('u4'),2)
        assert v.shape[1]==14 and ix.size>0
        def draw():
            blend,z=self.states[int(alpha)]
            self.ctx_call(35,(P,blend),(P,None),(U,0xFFFFFFFF))
            self.ctx_call(36,(P,z),(U,0))
            self.ctx_call(8,(U,0),(U,1),(P,ref(srv)))
            self.ctx_call(11,(P,vs),(P,None),(U,0))
            self.ctx_call(9,(P,ps),(P,None),(U,0))
            self.ctx_call(17,(P,fmt))
            self.ctx_call(18,(U,0),(U,1),(P,ref(vb)),(P,ref(U(56))),(P,ref(U(0))))
            self.ctx_call(19,(P,ib),(U,42),(U,0))
            self.ctx_call(12,(U,ix.size),(U,0),(I,0))
        return draw
    def read(self):
        self.ctx_call(47,(P,self.cp),(P,self.rt))
        data=Data()
        require(call(self.ctx,14,I,(P,self.cp),(U,0),(U,1),(U,0),(P,ref(data))))
        pix=np.frombuffer(c.string_at(data.ptr,data.row*self.h),dtype='<f2').reshape(self.h,-1,4)[:,:self.w,:3].astype('f')
        self.ctx_call(15,(P,self.cp),(U,0))
        assert np.isfinite(pix).all()
        return pix
    def close(self):
        for ptr in reversed(self.objects):call(ptr,2,U)
        self.objects=[]


HOST="""
cbuffer Global : register(b0) {
   row_major float4x4 UNITY_MATRIX_V;
   row_major float4x4 UNITY_MATRIX_VP;
   float4 Auge;
   float4 _Strom,_Fallwind;
};
#define _Gewitter Auge.w
#define _WorldSpaceCameraPos Auge.xyz
#define unity_ObjectToWorld float4x4(1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1)
#define UnityObjectToWorldNormal(v) normalize(v)
#define _TopLight float3(.275,.367,.474)
#define _BottomLight float3(.081,.063,.07)
#define _FogWater float3(.192,.256,.332)
#define _WorldSpaceLightPos0 float4(-.57,.476,.826,0)
#define _LightColor0 (float4(2.14,1.438,.809,1.)*(1-.5*_Gewitter))
#define SHADOW_COORDS(k)
#define TRANSFER_SHADOW(x)
#define SHADOW_ATTENUATION(x) .85
#define UNITY_DECLARE_DEPTH_TEXTURE(tex)
#define SAMPLE_DEPTH_TEXTURE_PROJ(tex,pos) 1000.
#define LinearEyeDepth(k) (k)
#define ComputeScreenPos(k) (k)
Texture2D _Wirbel:register(t0);
SamplerState _W:register(s0);
#define tex2D(s,uv) s.Sample(_W,uv)
"""
def host(name):
    lines=[]
    for line in code(name).splitlines():
        if line.strip().startswith(('#include','float4 _Strom','float3 _TopLight','float _Gewitter','sampler2D _Wirbel')):continue
        lines.append(line)
    return HOST+'\n'.join(lines)
STONE=HOST+"""
struct In{float4 v:POSITION;float3 n:NORMAL;float4 c:TEXCOORD0;float4 uv:TEXCOORD1;};
struct V{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 c:TEXCOORD2;};
V vs(In a){V o;o.p=a.v.xyz;o.pos=mul(UNITY_MATRIX_VP,a.v);o.n=a.n;o.c=a.c;return o;}
float4 ps(V i):SV_Target {
 float3 n=normalize(i.n);
 float3 L=normalize(_WorldSpaceLightPos0.xyz);
 float d=distance(i.p,_WorldSpaceCameraPos);
 float h=max(0.,d-6.);
 float fog=1.-exp2(-h*(.0075+.000046*h));
 float3 col;
 if(i.c.a>.5){
   float3 axis=n*n;axis*=axis;axis/=max(.001,axis.x+axis.y+axis.z);
   float3 p=i.p*.24;
   float3 a=tex2D(_Wirbel,p.zy).xyz*axis.x+tex2D(_Wirbel,p.xz).xyz*axis.y+tex2D(_Wirbel,p.xy).xyz*axis.z;
   float3 shade=lerp(_BottomLight,_TopLight,.5+.5*n.y)+_LightColor0.rgb*.31*saturate(dot(L,n));
   col=a*shade*i.c.rgb*.88+.011*_TopLight;
 }else{
   float2 x=i.p.xz;
   float wave=.5+.5*cos(x.x*.6+sin(x.y*1.8+_Strom.x*1.4)+x.y*.7+_Strom.x*.74);
   float3 a=tex2D(_Wirbel,x*.443+_Strom.x*.044).rgb;
   float fres=pow(1.-saturate(normalize(_WorldSpaceCameraPos-i.p).y),3.);
   col=float3(.032,.132,.173)*(.217+.483*wave)+a*_TopLight*(.23+1.231*fres);
 }
 return float4(lerp(col,float3(.083,.137,.199),fog),1);
}
"""


def stone_parts():
    if not geos:fall.bauen()
    def mesh(face,raw):
        n=face['count'];start=face['offset']
        p=np.ndarray((n,3),'<f4',buffer=raw,offset=start,strides=(36,4))
        normal=np.ndarray((n,3),'<f4',buffer=raw,offset=start+12,strides=(36,4))
        c=np.ndarray((n,3),'u1',buffer=raw,offset=start+24,strides=(36,1))
        ix=np.frombuffer(raw,'<u4',face['indices'],start+36*n)
        return p,normal,(c/255.)**2,ix
    def verts(p,n,col,type=1):
        a=len(p)
        return np.column_stack((p,n,np.broadcast_to(col,(a,3)),np.full(a,type),np.zeros((a,4))))
    for face in geos:
        p,n,col,ix=mesh(face,blob)
        yield verts(p,n,col),ix
    # Compare against the previous terrain and granite, reading only the affected meshes.
    with open(D/'Welt2.json',encoding='utf8') as f:w=json.load(f)
    raw=np.memmap(D/'Welt2.bin','r',dtype='u1') if False else np.memmap(D/'Welt2.bin',mode='r',dtype='u1')
    for o in w["objects"]:
        if o['label'] not in ('Granit','Absatz','Stamm'):continue
        v=o['v'];x,y,z=v[:3]
        if x<30 or z>25 or z< -68 or o['mesh']<0:continue
        p,n,c,ix=mesh(w['geos'][o['mesh']],raw)
        rot=Rotation.from_quat(v[3:7]).as_matrix()
        yield verts((p*v[7:])@rot.T+v[:3],unit((n/v[7:])@rot.T),c),ix
    mask=np.s_[280:761:2,514:833:2]
    grid=np.stack((X[mask],Z[mask],HGT[mask]),-1)
    n=unit(np.cross(np.gradient(grid,axis=1),np.gradient(grid,axis=0)))
    yield verts(transform(grid).reshape(-1,3),transform(n).reshape(-1,3),[.58,.65,.49]),triang(*grid.shape[:2]).ravel()
    yield verts(np.array([[21,.21,-89],[106,.21,-89],[106,.21,40],[21,.21,40]]),
                np.tile([0,1,0],(4,1)),[1,1,1],0),np.array([0,1,2,0,2,3])


def scene(R,water=True):
    stone=R.shaders(STONE)
    src=ROOT.parent.parent/'Unity/Assets/Aschflut/Resources/Material/rock_face_03_diff_2k.jpg'
    img=np.array(Image.open(src).convert('RGBA'))
    granite=R.tex(img.shape[1],img.shape[0],29,40,source=img)
    actions=[R.primitive(stone,granite,False,v,ix) for v,ix in stone_parts()]
    if water:
        water=R.shaders(host('Kaskade'))
        fog=R.shaders(host('KaskadeSpruehen'))
        noise=np.fromfile(ROOT/'KaskadeFluss.bytes',dtype='u1',offset=4,count=384*384*4)
        swirl=R.tex(384,384,28,40,source=noise)
        for flow in werk.bauen():
            actions.append(R.primitive(water,swirl,True,*flow.fall.buffers()))
            actions.append(R.primitive(fog,swirl,True,*flow.dunst.buffers()))
    return actions

CAM=[
    ([40.5,3.35,-43.5],[44.6,3.9,-52.5],56),
    ([65,3.1,-3.5],[85,7.7,-3],54),
    ([57,3.5,-23],[85,7,-3],49),
    ([44.75,2.38,-44.1],[44.2,2.9,-50.5],53),
    ([40.3,3.12,-45.67],[44.,1.4,-50.5],49),
    ([71.8,2.9,-6.8],[84.,5.2,-4],55),
    ([51.,3.12,-42.35],[44.1,3.4,-52.5],48),
    ([75.7,2.54,-8.7],[83.,2.74,-5],51),
    ([69.,27.,-26],[80.,3.,-4],52),
    ([35.,17.,-42.],[45.,3.,-54],60),
    ([33,4.,-33],[45,3.5,-53],48),
    ([46,4.,-7.],[85,7,-3],48),
]
def einblick(r,draws,n=0,t=3.47,regen=0,schnee=0):
    r.scene(*CAM[n],t,regen,schnee)
    for act in draws:act()
    return r.read()
def ausgabe(pix):
    x=np.clip(pix,0.,5.)
    rgb=np.clip(x*(2.25*x+.085)/(x*(2.32*x+.695)+.167),0.,1.)**(1/2.2)
    raw=io.BytesIO()
    Image.fromarray(np.uint8(rgb*255)).save(raw,'JPEG',quality=91)
    print(base64.b64encode(raw.getvalue()).decode())
if __name__=="__main__":
    import sys
    r=Renderer()
    try:
        draws=scene(r)
        for i in sys.argv[1:] or [0]:
            ausgabe(einblick(r,draws,int(i)))
    finally:r.close()
