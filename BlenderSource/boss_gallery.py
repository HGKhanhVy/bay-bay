"""Gom 14 tàu mẹ (LOD0) vào một file để xem chung. Texture liên kết tới ảnh trong Assets, không nhân đôi dung lượng.
blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P BlenderSource/boss_gallery.py"""
import bpy
from pathlib import Path
from mathutils import Vector as V
H=Path(__file__).resolve().parent;MS=H/'Motherships';OUT=MS/'Expedition_Bosses.blend';TEX=H.parent/'Assets/_Game/Models/Boss'
bpy.context.preferences.filepaths.save_version=0
NAMES='Goliath Leviathan Hydra Tempest Aegis HiveQueen Kraken Eclipse Chronos Ragnarok Archangel Abyss Oblivion Omega'.split()
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.context.preferences.filepaths.save_version=0;sc=bpy.context.scene
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
def label(text,loc,size,col):
    c=bpy.data.curves.new('Label_'+text,'FONT');c.body=text;c.size=size;c.align_x='CENTER';o=bpy.data.objects.new('Label_'+text,c);o.location=loc;o.rotation_euler=(0,0,3.14159265);col.objects.link(o)
    m=bpy.data.materials.get('Label') or bpy.data.materials.new('Label');m.diffuse_color=(1,1,1,1);m.use_nodes=True
    b=m.node_tree.nodes.get('Principled BSDF')
    if b:b.inputs['Base Color'].default_value=(1,1,1,1);b.inputs['Emission Color'].default_value=(1,1,1,1);b.inputs['Emission Strength'].default_value=1
    c.materials.append(m)
for i,n in enumerate(NAMES):
    f=MS/f'{n}Boss'/f'{i+1:02d}_{n}_Boss.blend'
    with bpy.data.libraries.load(str(f),link=False) as (a,b):b.objects=list(a.objects);
    objs=[o for o in b.objects if o];mine=set(objs)
    # chỉ giữ cây khớp của tàu, bỏ đèn, máy quay, bản LOD khác
    def top(o):
        while o.parent:o=o.parent
        return o
    root=next(top(o) for o in objs if o.type=='MESH' and o.name.split('.')[0]=='Hull')
    keep=[o for o in objs if top(o)==root];col=bpy.data.collections.new(f'{i+1:02d}_{n}');sc.collection.children.link(col)
    for o in objs:
        if o in keep:col.objects.link(o)
        else:bpy.data.objects.remove(o)
    for o in keep:
        o.animation_data_clear();o.hide_viewport=o.hide_render=False;o.hide_set(False)
        if o.type=='EMPTY':o.empty_display_size=min(o.empty_display_size,2)
        if o.type=='MESH':
            for m in o.data.materials:
                if m and m.use_nodes:
                    for t in m.node_tree.nodes:
                        if t.type=='TEX_IMAGE' and t.image:
                            if t.image.packed_file:t.image.unpack(method='REMOVE')
                            t.image.filepath=bpy.path.relpath(str(TEX/f'{n}_LOD0.png'));t.image.name=n+'_LOD0';t.image.reload()
    x,y=-(i%5)*380+760,-(i//5)*400;root.location=root.location+V((x,y,0));root['boss']=n
    label(f'{i+1:02d} {n.upper()}',(x,y+165,-60),24,col);print('GALLERY',n,len(keep),flush=True)
w=bpy.data.worlds.new('Sky');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.35,.5,.75,1);w.node_tree.nodes['Background'].inputs[1].default_value=.9
s=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));s.data.energy=3;s.rotation_euler=(.7,.3,2.6);sc.collection.objects.link(s)
cam=bpy.data.objects.new('Camera',bpy.data.cameras.new('Camera'));cam.location=(0,1150,1050);cam.data.clip_end=9000;cam.data.lens=29;sc.collection.objects.link(cam);cam.rotation_euler=(V((0,-330,0))-cam.location).to_track_quat('-Z','Y').to_euler();sc.camera=cam
bpy.data.orphans_purge(do_recursive=True);bpy.ops.wm.save_as_mainfile(filepath=str(OUT),compress=True)
sc.render.engine='BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in sc.render.bl_rna.properties['engine'].enum_items] else 'BLENDER_WORKBENCH';sc.view_settings.view_transform='Standard';sc.render.resolution_x=1920;sc.render.resolution_y=1080;sc.render.filepath=str(MS/'Expedition_Bosses.png');bpy.ops.render.render(write_still=True);print('GALLERY OK')
