"""Backt die Fernbänder (Schindel, Schiefer, Bruchstein) aus den feinen Teilen: gerade Aufsicht, Farbe, Normal, Maske.
blender -b -P fern.py, danach python atlas.py stein. 8 m Breite, vierfach wiederholt."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from bauen import *;from bild import *;import teile
W_,H_=1024,149
def lauf(name,N,hoehe):
    for o in list(bpy.data.objects):bpy.data.objects.remove(o)
    ob=[objekt(fuege([(N[i%len(N)],Matrix.Translation((i*2,0,0)))]),f'F{i}') for i in range(-1,5)];s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=16;s.cycles.use_denoising=False;s.view_settings.view_transform='Raw';s.render.resolution_x,s.render.resolution_y=W_,H_;s.render.image_settings.file_format='OPEN_EXR';s.render.image_settings.color_depth='32';s.render.pixel_aspect_x=1;s.render.pixel_aspect_y=(hoehe/H_)/(8/W_);s.render.threads_mode='FIXED';s.render.threads=8
    c=bpy.data.cameras.new('K');c.type='ORTHO';c.sensor_fit='HORIZONTAL';c.ortho_scale=8;o=bpy.data.objects.new('K',c);bpy.context.collection.objects.link(o);o.location=(4,-5,hoehe/2);o.rotation_euler=(PI/2,0,0);s.camera=o;aus={}
    for was in('c','n','m'):
        for k in MAT[:2]:
            m=bpy.data.materials[k];nt=m.node_tree;bs=[n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'][0];out=[n for n in nt.nodes if n.type=='OUTPUT_MATERIAL'][0];e=nt.nodes.get('EM') or nt.nodes.new('ShaderNodeEmission');e.name='EM'
            if was=='c':src=[l.from_socket for l in nt.links if l.to_socket==bs.inputs['Base Color']][0]
            elif was=='n':src=[l.from_socket for l in nt.links if l.to_socket==bs.inputs['Normal']][0];v=nt.nodes.new('ShaderNodeVectorMath');v.operation='MULTIPLY_ADD';v.inputs[1].default_value=(.5,.5,.5);v.inputs[2].default_value=(.5,.5,.5);nt.links.new(src,v.inputs[0]);src=v.outputs[0]
            else:
                src=[n for n in nt.nodes if n.type=='SEPARATE_COLOR'][0];al=[n for n in nt.nodes if n.type=='TEX_IMAGE' and n.image.filepath.endswith('_m.png')][0];co=nt.nodes.new('ShaderNodeCombineColor');ao=nt.nodes.new('ShaderNodeAmbientOcclusion');ao.inputs['Distance'].default_value=.08;mu=nt.nodes.new('ShaderNodeMath');mu.operation='MULTIPLY';nt.links.new(ao.outputs['AO'],mu.inputs[0]);nt.links.new(src.outputs[1],mu.inputs[1]);nt.links.new(src.outputs[0],co.inputs[0]);nt.links.new(mu.outputs[0],co.inputs[1]);nt.links.new(al.outputs[1],co.inputs[2]);src=co.outputs[0]
            nt.links.new(src,e.inputs[0]);nt.links.new(e.outputs[0],out.inputs[0])
        p=ARBEIT+f'/fern-{was}.exr';s.render.filepath=p;z=sperre();bpy.ops.render.render(write_still=True);z.close();im=bpy.data.images.load(p,check_existing=False);im.colorspace_settings.name='Non-Color';a=np.empty(W_*H_*4,np.float32);im.pixels.foreach_get(a);aus[was]=a.reshape(H_,W_,4)[::-1,:,:3].copy();bpy.data.images.remove(im)
    c=np.clip(aus['c'],0,1);c=np.where(c<.0031308,c*12.92,1.055*c**(1/2.4)-.055);q=aus['n']*2-1;n=np.dstack([q[...,0],q[...,2],-q[...,1]]);n/=np.linalg.norm(n,axis=2,keepdims=True)+1e-6;m=aus['m'];u=lambda a:np.tile((np.clip(a,0,1)*255+.5).astype(np.uint8),(1,4,1));np.savez(f'{T}{name}.npz',c=u(c),n=u(n*.5+.5),m=u(np.dstack([m[...,0],m[...,1],m[...,1],m[...,2]])));print('FERN',name,(c.mean((0,1))*255).round(),n.mean((0,1)).round(2),flush=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
for k in MAT:stoff(k)
flach=lambda x,s,h:Vector((x,-h,s))
for art in('schindel','schiefer'):
    L=[]
    for i in range(4):
        b=Bau(f'fern{art}{i}',0);teile.decke(b,art,0,SL,7,0,G,PF=flach);teile.decke(b,art,-SL/7,0,1,0,G,PF=flach);L.append(verdeckung(b.fertig(),10,.6))
    lauf(art+'fern',L,SL)
L=[]
for i in range(4):b=Bau(f'fernmauer{i}',0);teile.mauer(b,0,2,0,1.5,moos=.35);L.append(verdeckung(b.fertig(),10,.6))
lauf('mauerfern',L,1.5)
