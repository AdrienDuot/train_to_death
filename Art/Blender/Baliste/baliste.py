"""Blender 4.3. Run in a fresh scene. Output next to the script."""
import bpy as b, math, sys
from mathutils import Vector as V
from pathlib import Path
out=Path(__file__).resolve().parent
s=b.data.scenes.new('Baliste V1')
b.context.window.scene=s
s.render.engine='CYCLES'
s.cycles.samples=12
s.cycles.use_denoising=False
s.render.resolution_percentage=100
s.render.resolution_x=s.render.resolution_y=820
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
turret=empty('Tourelle');turret.parent=base;turret.location.z=1.95
parent=base
def finish(o,name,m):
 o.name=name;o.data.materials.append(m);o.parent=parent
 if parent==turret:o.location.z-=1.95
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
parent=turret
cyl('Couronne',(0,0,1.94),.61,.2,plum)
orb('Dos',(-.18,0,2.1),(1.52,.52,.25),meat)
for i in (-1,1):
 sweep('Arc',[(.65,.09*i,2.22,.22),(.87,.55*i,2.31,.23),(.86,1*i,2.34,.18),(.66,1.5*i,2.31,.14),(.22,1.89*i,2.29,.08),(.1,2.12*i,2.4,.012)],bone)
 sweep('Tendon',[(.22,1.89*i,2.29,.042),(-1.32,0,2.32,.045)],red)
 sweep('Crête',[(-1.65,.24*i,2.44,.01),(-1.25,.34*i,2.24,.13),(-.4,.41*i,2.14,.07),(.52,.31*i,2.21,.13)],bone)
 orb('Ligament',(.79,.49*i,2.27),(.23,.24,.18),meat)
arrows=[]
for i in (0,-1,1):
 y=.265*i
 arrows.append([sweep('Épine',[(-1.41,y,2.36,.04),(-.97,y,2.37,.091),(1.31,y,2.37,.074)],plum),
 sweep('Pointe',[(1.03,y,2.37,.012),(1.3,y,2.37,.155),(1.98,y,2.37,.002)],bone),
 sweep('Nervure',[(-1.35,y,2.43,.018),(1.32,y,2.46,.028)],red)])
sac=orb('Poche explosive',(.98,0,2.46),(.29,.215,.235),amber)
parent=None
b.ops.mesh.primitive_plane_add(size=200)
finish(b.context.object,'Fond',ground)
for p,power,size,color in [((4,-5,8),930,5,(1,.78,.62)),((-4,3,6),1100,4,(1,.54,.31)),((0,1,9),490,6,(.68,.73,1))]:
 b.ops.object.light_add(type='AREA',location=p)
 l=b.context.object;l.data.energy=power;l.data.size=size;l.data.color=color;l.rotation_euler=(V((0,0,1))-l.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add();cam=s.camera=b.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=6.05
def shot(name,p,triple=False,explosive=False,active=0):
 cam.location=p;cam.rotation_euler=(V((0,0,1.23))-cam.location).to_track_quat('-Z','Y').to_euler()
 for j,group in enumerate(arrows):
  for o in group:o.hide_render=o.hide_viewport=bool(j and not triple)
  group[2].data.materials[0]=amber if active==j==0 or (active==1 and j) else red
 sac.hide_viewport=sac.hide_render=not explosive
 sac.data.materials[0]=amber if active==2 else meat
 if '--skip-render' not in sys.argv:
  s.render.filepath=str(out/(name+'.png'));b.ops.render.render(write_still=True)
hero=(6,-9,8)
shot('Base',hero)
shot('Dessus',(0,0,10))
shot('Profil',(0,-10,2.5))
shot('Triple',hero,True,False,1)
shot('Explosif',hero,False,True,2)
shot('Cumul',hero,True,True,1)
if '--save-study' in sys.argv:
 # Timeline markers switch between visual variants in the saved file.
 s.frame_start=1
 s.frame_end=6
 cam.location=hero
 cam.rotation_euler=(V((0,0,1.23))-cam.location).to_track_quat('-Z','Y').to_euler()
 for frame,(title,triple,explosive,active) in enumerate([
     ('01 Base',False,False,0),('02 Triple',True,False,1),
     ('03 Explosif',False,True,2),('04 Cumul - triple',True,True,1),
     ('05 Cumul - explosif',True,True,2),('06 Cumul - simple',True,True,0)],1):
  s.timeline_markers.new(title,frame=frame)
  for j,group in enumerate(arrows):
   for o in group:
    for key in ('hide_render','hide_viewport'):
     setattr(o,key,bool(j and not triple))
     o.keyframe_insert(data_path=key,frame=frame)
  for key in ('hide_render','hide_viewport'):
   setattr(sac,key,not explosive)
   sac.keyframe_insert(data_path=key,frame=frame)
 for o,values in [(arrows[0][2],[1,0,0,0,0,1]),(arrows[1][2],[0,1,0,1,0,0]),(arrows[2][2],[0,1,0,1,0,0]),(sac,[0,0,1,0,1,0])]:
  m=meat.copy()
  o.data.materials[0]=m
  inputs=m.node_tree.nodes.get('Principled BSDF').inputs
  inputs['Emission Color'].default_value=(1,.18,.01,1)
  for frame,on in enumerate(values,1):
   inputs['Emission Strength'].default_value=4*on
   inputs['Emission Strength'].keyframe_insert('default_value',frame=frame)
 s.frame_set(1)
 for area in b.context.screen.areas:
  if area.type=='VIEW_3D':
   area.spaces.active.region_3d.view_perspective='CAMERA'
   area.spaces.active.shading.color_type='MATERIAL'
   area.spaces.active.overlay.show_overlays=False
 b.ops.wm.save_as_mainfile(filepath=str(out/'Baliste.blend'))
