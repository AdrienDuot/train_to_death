"""Blender 4.3. Run in a fresh scene. Output next to the script."""
import bpy as b, math, sys
from mathutils import Vector as V
from pathlib import Path
out=Path(__file__).resolve().parent
s=b.data.scenes.new('Chambre gastrique V1')
b.context.window.scene=s
s.render.engine='CYCLES'
s.cycles.samples=6
s.cycles.use_denoising=False
s.render.resolution_percentage=100
s.render.resolution_x=s.render.resolution_y=740
s.world=b.data.worlds.new('Studio')
s.world.color=(.25,.18,.24)
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
def material(name,color,metal=0,glow=0):
 m=b.data.materials.new(name);m.use_nodes=True
 c=tuple((i/255)**2.2 for i in bytes.fromhex(color))+(1,)
 m.diffuse_color=c
 p=m.node_tree.nodes.get('Principled BSDF').inputs
 p['Base Color'].default_value=c;p['Metallic'].default_value=metal
 p['Emission Color'].default_value=c;p['Emission Strength'].default_value=glow
 return m
bone=material('Ivoire','efbe8c')
amber=material('Ambre','ff640d',0,2.8)
meat=material('Bordeaux','942840')
plum=material('Prune','50182e')
dark=material('Fer','3c2527',.42)
bronze=material('Bronze','b26a38',.46)
red=material('Tendon','de4e32')
tip=material('Corne','ffc063')
ground=material('Studio','2c1c27')
def empty(name):
 o=b.data.objects.new(name,None);s.collection.objects.link(o);return o
base=empty('Wagon')
parent=base
def finish(o,name,m):
 o.name=name;o.data.materials.append(m);o.parent=parent
 return o
def orb(name,pos,scale,m,n=2):
 b.ops.mesh.primitive_ico_sphere_add(subdivisions=n,radius=1,location=pos)
 o=b.context.object;o.scale=scale;return finish(o,name,m)
def cyl(name,p,r,h,m,side=False,n=12):
 b.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=h,location=p,rotation=(math.pi/2 if side else 0,0,0))
 o=finish(b.context.object,name,m)
 mod=o.modifiers.new('Chanfrein','BEVEL');mod.width=.035;mod.segments=1
 return o
def sweep(name,path,m,n=7):
 # Faceted tapered cross sections, four numbers per station.
 v=[];f=[]
 pts=[V(q[:3]) for q in path]
 for i,p in enumerate(pts):
  t=(pts[min(i+1,len(pts)-1)]-pts[max(0,i-1)]).normalized()
  if not i:u=t.cross(V((0,0,1)) if abs(t.z)<.92 else V((1,0,0))).normalized()
  else:u=(u-t*t.dot(u)).normalized()
  w=t.cross(u);r=path[i][3]
  for j in range(n):
   a=j*math.tau/n;v.append(p+r*(u*math.cos(a)+w*math.sin(a)))
   if i:
    k=i*n+j;l=i*n+(j+1)%n;f.append((k-n,l-n,l,k))
 f.extend([tuple(reversed(range(n))),tuple(range(len(v)-n,len(v)))])
 mesh=b.data.meshes.new(name);mesh.from_pydata(v,[],f);mesh.update()
 o=b.data.objects.new(name,mesh);s.collection.objects.link(o);return finish(o,name,m)
orb('Châssis',(0,0,.74),(2.26,.89,.46),dark)
orb('Thorax',(0,0,1.23),(2.05,.99,.65),plum)
for i in (-1,1):
 cyl('Attelage',(2.23*i,0,.7),.19,.18,bronze)
 for x in (-1.34,0,1.34):
  for y,r,h,m in [(.82,.57,.26,bronze),(.97,.47,.07,dark),(1.04,.19,.13,bronze),(1.12,.11,.06,tip)]:
   cyl('Roue',(x,y*i,.57),r,h,m,True)
 sweep('Bielle',[(-1.34,1.045*i,.57,.078),(1.34,1.045*i,.57,.078)],bronze,4)
 for j in range(3):
  sweep('Faisceau',[(-2,.35*i,1.12,.05),(-1.3,.69*i,1.18+.13*j,.17),(0,.83*i,1.22+.12*j,.18),(1.3,.72*i,1.12+.13*j,.16),(2,.33*i,1.14,.02)],meat if j!=1 else plum)
 for x in (-1.52,-.94,.94,1.52):
  sign=1 if x>0 else -1
  sweep('Côte',[(x-.16*sign,.7*i,.91,.06),(x,.89*i,1.21,.155),(x,.79*i,1.53,.15),(x+.09*sign,.57*i,1.75,.11),(x+.28*sign,.38*i,1.9,.012)],bone)
 for j in (-1,1):
  sweep('Carapace',[(.24*j,.97*i,1.27,.015),(.78*j,.95*i,1.19,.15),(1.36*j,.84*i,1.25,.18),(2.18*j,.44*i,1.42,.018)],bone)
 orb('Articulation',(0,.949*i,1.35),(.32,.08,.16),dark)
 orb('Noyau',(0,1.02*i,1.35),(.17,.044,.085),amber)
cyl('Pivot',(0,0,1.76),.68,.24,bronze)
from math import sin,cos,pi
acid=material('Acide fluorescent','69ff18',0,.55)
lime=material('Lymphe','baff39',0,1.5)
skin=material('Membrane','41881b')
rose=material('Corolle','c03750')
cap=material('Chapeau','ac3651')
gills=material('Lamelles','83ff24',0,1.6)
s.frame_start=1;s.frame_end=144;s.render.fps=24
def pulse(o):
 start=o.scale.copy()
 for f in range(1,146,12):
  o.scale=start*(1+.024*sin((f-1)*pi/24))
  o.keyframe_insert('scale',frame=f)
# One central stomach, supported by symmetrical bone hoops.
sac=orb('Poche gastrique',(-.42,0,2.32),(1.27,1.02,1.28),acid,2)
pulse(sac)
for side in (-1,1):
 for j in (-1,0,1):
  x=-.42+.79*j
  y=side*(1-.18*abs(j))
  sweep('Arc costal',[(x-.15,.61*side,1.32,.17),(x-.12,.92*y,1.82,.165),(x,1.09*y,2.38,.127),(x+.08,1.01*y,2.89-.12*abs(j),.094),(x+.14,.74*y,3.35-.23*abs(j),.013)],bone)
 for j in (-1,1):
  x=-.42+.38*j
  sweep('Veine',[(x,.7*side,1.55,.11),(x-.06,.988*side,2.22,.07),(x+.15,.92*side,2.86,.037),(x,.73*side,3.14,.003)],skin)
 sweep('Muscle dorsal',[(-1.91,.28*side,1.47,.1),(-1.61,.44*side,2.14,.17),(-1.35,.36*side,2.97,.114),(-.8,.27*side,3.5,.055),(-.29,.2*side,3.56,.01)],plum)
sweep('Gorge',[(.07,0,1.69,.33),(.75,0,1.89,.45),(1.05,0,2.35,.35),(1.17,0,2.63,.31)],meat,10)
# Local flower Z points up and forward.
flower=empty('Fleur carnivore');flower.parent=base
flower.location=(1.08,0,2.48);flower.rotation_euler.y=1.02
parent=flower
cyl('Calice',(0,0,.08),.435,.22,plum)
orb('Gorge lumineuse',(0,0,.22),(.32,.32,.31),lime)
for i in range(8):
 a=i*pi/4
 hinge=empty('Ouverture');hinge.parent=flower
 hinge.location=(.315*cos(a),.315*sin(a),.12);hinge.rotation_euler.z=a
 parent=hinge
 # Ridges and lips follow each blade of the flower.
 verts=[];faces=[]
 for z,x,w in [(0,0,.128),(.28,.184,.225),(.58,.154,.21),(.87,.028,.132),(1.08,-.157,.006)]:
  verts.extend([(x,-w,z),(x+.56*w,0,z),(x,w,z),(x-.19*w,0,z)])
 for j in range(4):
  for k in range(4):
   u=j*4+k;v=j*4+(k+1)%4
   faces.append((u,v,v+4,u+4))
 faces.extend([(3,2,1,0),(16,17,18,19)])
 mesh=b.data.meshes.new('Pétale');mesh.from_pydata(verts,[],faces);mesh.update()
 o=b.data.objects.new('Pétale',mesh);s.collection.objects.link(o);finish(o,'Pétale',meat if i%2 else plum)
 mesh.materials.append(rose)
 for poly in mesh.polygons[:16]:poly.material_index=int(poly.index%4>=2)
 sweep('Lèvre ivoire',[(0,-.125,0,.026),(.184,-.225,.28,.042),(.154,-.21,.58,.044),(.028,-.132,.87,.036),(-.157,0,1.08,.008)],bone)
 sweep('Pistil',[(.046,0,.31,.036),(.067,0,.59,.052),(-.057,0,.83,.012)],acid)
 for f in (1,26,38,47,57,83,99,111,124,135,144):
  hinge.rotation_euler.y=(1.03 if i%2 else 1.24) if f in (38,47,111,124) else -.11
  hinge.keyframe_insert('rotation_euler',frame=f)
# Fungal growth on both flanks and rear of the sac.
mut=empty('Mutation - Flaque corrosive');mut.parent=base
parent=mut
for side in (-1,1):
 for x,y,z,r in [(-1.61,.59,2.66,.39),(-1.34,.92,2.27,.29),(-.9,.76,3.34,.275),(-1.79,.21,2.32,.22)]:
  y*=side
  sweep('Pied',[(x+.22,y*.69,z-.63,r*.42),(x-.04,y*.95,z-.29,r*.25),(x,y,z,r*.36)],bone)
  orb('Lamelles',(x,y,z),(r,r,r*.23),gills)
  sweep('Chapeau',[(x,y,z+.02,r*1.055),(x,y,z+.16*r,r),(x+.05,y,z+.58*r,r*.51),(x+.05,y,z+.66*r,r*.12)],cap,10)
for f,val in [(1,0),(63,0),(77,1),(144,1)]:
 mut.scale=(val,)*3;mut.keyframe_insert('scale',frame=f)
for f,val in [(1,.05),(83,.05),(101,2),(124,2),(141,.05)]:
 inp=gills.node_tree.nodes.get('Principled BSDF').inputs['Emission Strength']
 inp.default_value=val;inp.keyframe_insert('default_value',frame=f)
parent=None
b.ops.mesh.primitive_plane_add(size=200)
finish(b.context.object,'Fond',ground)
for p,power,size,color in [((4,-5,8),930,5,(1,.78,.62)),((-4,3,6),1100,4,(1,.54,.31)),((0,1,9),490,6,(.68,.73,1))]:
 b.ops.object.light_add(type='AREA',location=p)
 l=b.context.object;l.data.energy=power;l.data.size=size;l.data.color=color;l.rotation_euler=(V((0,0,1))-l.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add();cam=s.camera=b.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=6.05
cam.data.ortho_scale=5.9
hero=(7,-10,8)
def view(p,f):
 s.frame_set(f);cam.location=p
 cam.rotation_euler=(V((0,0,1.82))-cam.location).to_track_quat('-Z','Y').to_euler()
for f,title in [(1,'Repos'),(42,'Crachat'),(63,'Croissance'),(83,'Mutation'),(116,'Flaque corrosive')]:
 s.timeline_markers.new(title,frame=f)
view(hero,42)
for area in b.context.screen.areas:
 if area.type=='VIEW_3D':
  area.spaces.active.region_3d.view_perspective='CAMERA'
  area.spaces.active.shading.color_type='MATERIAL'
  area.spaces.active.overlay.show_overlays=False
s.render.filepath='//Rendu/'
if '--save-study' in sys.argv:b.ops.wm.save_as_mainfile(filepath=str(out/'Chambre.blend'))
if '--render-study' in sys.argv:
 for name,p,f in [('Crachat',hero,42),('Flaque',hero,116),('Repos',hero,1),('Mutation',hero,83),('Profil',(0,-11,3),42),('Dessus',(0,0,11),116)]:
  view(p,f);s.render.filepath=str(out/(name+'.png'));b.ops.render.render(write_still=True)
