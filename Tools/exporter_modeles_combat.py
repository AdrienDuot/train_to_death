"""Exporter les études Blender en FBX sans modifier les sources.
Lancer avec : blender -b -t 1 -P Tools/exporter_modeles_combat.py
"""
import bpy
from pathlib import Path
import hashlib

root=Path(__file__).resolve().parents[1]
out=root/'Assets/Resources/Art/Models'
out.mkdir(parents=True,exist_ok=True)
sources=[('Baliste','Art/Blender/Baliste/Baliste.blend'),('Gastrique','Art/Blender/Gastrique/Chambre.blend')]
sources += [(name,'Art/Blender/Bestiaire/Exports/'+name+'.glb') for name in ('Rampant','Traqueur','Fouisseur','Cuirasse','Cracheur')]
for name,source in sources:
    source=root/source
    if source.suffix=='.blend':
        bpy.ops.wm.open_mainfile(filepath=str(source))
        bpy.context.scene.frame_set(1)
        bpy.ops.object.select_all(action='DESELECT')
        def wagon_child(obj):
            while obj:
                if obj.name=='Wagon': return True
                obj=obj.parent
            return False
        objects=[o for o in bpy.context.scene.objects if o.type in {'MESH','EMPTY'} and wagon_child(o) and not o.hide_render]
    else:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=str(source))
        objects=[o for o in bpy.context.scene.objects if o.type in {'MESH','ARMATURE','EMPTY'}]
    for obj in objects: obj.select_set(True)
    if not objects: raise RuntimeError('Aucun objet à exporter : '+name)
    bpy.context.view_layer.objects.active=objects[0]
    dst=out/(name+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(dst),use_selection=True,object_types={'MESH','ARMATURE','EMPTY'},
        add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',path_mode='AUTO')
    guid=hashlib.md5(('ttd-fbx-'+name).encode()).hexdigest()
    (out/(name+'.fbx.meta')).write_text('fileFormatVersion: 2\nguid: '+guid+'\n')
    print('TTD_EXPORT',name,len(objects),dst.stat().st_size)
