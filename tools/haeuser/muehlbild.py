"""Bilder der Mühleneinrichtung im Fackellicht. bash lauf.sh muehlbild.py steine|rad|truhe|kreuz|wand ZIEL.jpg   (STUFE=1|2)"""
import sys,os
HIER=os.path.dirname(os.path.abspath(__file__));sys.path[:0]=[HIER,HIER+'/../../Modelle']
import ding;from ding import *
Z='D:/Aschflut';ARB=Z+'/Pruefung/haeuser-arbeit';was,ziel=sys.argv[-2:];ST=os.environ.get('STUFE','0');G=float(os.environ.get('GUETE','1'))
bpy.ops.wm.open_mainfile(filepath=ARB+'/muehle.blend');ding.ZIEL=os.environ.get('MUEHLZIEL',ARB+'/muehle-neu');m=ding.fertigstoff('muehle')
for n in m.node_tree.nodes:
    if n.type=='BSDF_PRINCIPLED':n.inputs['Emission Strength'].default_value=0;[m.node_tree.links.remove(l) for l in n.inputs['Emission Strength'].links]
V={o.name:o for o in bpy.data.objects}
for o in V.values():o.hide_render=True
def her(n,p,dreh=None,h=1):
    q=V[n+(' nah' if ST=='0' else ' '+ST)];o=bpy.data.objects.new('B',q.data.copy());bpy.context.collection.objects.link(o);o.data.materials.clear();o.data.materials.append(m);o.data.polygons.foreach_set('material_index',[0]*len(o.data.polygons));o.matrix_world=Matrix.Translation(p)@(dreh or Matrix())@Matrix.Diagonal((1,1,h,1))
def flach(name,c,s,p,art):
    M=bpy.data.materials.new(name);M.use_nodes=True;nt=M.node_tree;nt.nodes.clear();k=K(nt);L=k.n('TexCoord').outputs['Object'];br=k.n('TexBrick',{'Vector':k.streck(L,(1,1,1)) if art=='boden' else k.n('CombineXYZ',[k.plus(k.n('SeparateXYZ',[L]).outputs[0],k.n('SeparateXYZ',[L]).outputs[1]),k.n('SeparateXYZ',[L]).outputs[2],0]).outputs[0],'Color1':(*c,1),'Color2':(*[x*.6 for x in c],1),'Mortar':(.01,.01,.01,1),'Scale':2.2,'Mortar Size':.025})
    h=k.plus(k.mal(br.outputs[1],-.6),k.mal(k.rausch(L,9,6,.6),.6));bs=k.n('BsdfPrincipled',{'Base Color':k.misch(.7,br.outputs[0],k.n('CombineColor',[k.rausch(L,3,6,.6)]*3).outputs[0],'MULTIPLY'),'Roughness':.8,'Normal':k.n('Bump',{'Strength':1,'Distance':.03,'Height':h}).outputs[0]});k.n('OutputMaterial',[bs.outputs[0]])
    bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.scale=s;bpy.ops.object.transform_apply(scale=True,location=True);o.data.materials.append(M)
flach('Boden',(.16,.15,.14),(30,30,.2),(0,0,-.1),'boden');flach('Wand',(.24,.20,.15),(30,.4,9),(0,1.6,4.4),'wand')
def licht(p,w,c,r=.12):l=bpy.data.lights.new('L','POINT');l.energy=w;l.color=c;l.shadow_soft_size=r;o=bpy.data.objects.new('L',l);bpy.context.collection.objects.link(o);o.location=p
X=lambda a:Matrix.Rotation(a,4,'X');Zd=lambda a:Matrix.Rotation(a,4,'Z');g=PI/180
if was=='steine':
    for i in range(3):her('mahlstein',(-1.4+i*1.4,0,0),Zd(i*2.1))
    K_=((-1.9,-3.7,1.75),(.1,0,.75),40)
elif was=='rad':
    for i in range(3):her('muehlrad',(0,.0,2.35),Zd(-PI/2)@X(i*120*g+.12))
    her('radwelle',(0,0,2.35),Zd(-PI/2)@X(.12));her('radlager',(0,-1.35,0),Zd(-PI/2));K_=((-1.7,-5.6,1.7),(0,0,2.1),50)
elif was=='truhe':her('muehltruhe',(-.75,0,0));her('muehltruhe_deckel',(-.75,.40,.64));her('muehltruhe',(1.0,.1,0),Zd(-.3));her('muehltruhe_deckel',Vector((1.0,.1,0))+Zd(-.3)@Vector((0,.40,.64)),Zd(-.3)@X(-1.2));K_=((-.6,-2.7,1.45),(.15,0,.42),42)
elif was=='kreuz':her('drehkreuz_fuss',(0,0,0));her('drehkreuz',(0,0,1.05),Zd(.35));K_=((-.9,-2.5,1.75),(0,0,.68),42)
else:
    for x,h in((-2.2,1),(2.2,1.0)):her('wandstaender',(x,1.4,0),None,h)
    K_=((-.8,-4.6,1.7),(0,1.2,2.2),60)
licht((-3.2,-1.6,2.6),190,(1,.52,.20));licht((3.4,-.8,2.6),150,(1,.52,.20));licht((0,-5,4.6),190,(1,.80,.62),.8);licht((-1,-3,5),60,(.45,.8,.9),1)
s=ding.zyklen(int(64*G));s.render.threads=int(os.environ.get('KERNE','8'));s.cycles.use_denoising=True;c=bpy.data.cameras.new('C');co=bpy.data.objects.new('C',c);bpy.context.collection.objects.link(co);co.location=K_[0];co.rotation_euler=(Vector(K_[1])-Vector(K_[0])).to_track_quat('-Z','Y').to_euler();c.angle=math.radians(K_[2]);s.camera=co
w=bpy.data.worlds.new('W');s.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.02,.03,.04,1);s.view_settings.view_transform='AgX';s.view_settings.exposure=.5
s.render.resolution_x,s.render.resolution_y=int(1500*G),int(940*G);s.render.image_settings.file_format='JPEG';s.render.image_settings.quality=92;s.render.filepath=ziel;bpy.ops.render.render(write_still=True);print('BILD',ziel)
