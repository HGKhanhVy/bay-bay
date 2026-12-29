"""Run with background Blender after evolution.py. Pass T5 for final forms only."""
from pathlib import Path
import bpy, sys
from mathutils import Vector
base=Path(__file__).resolve().parent
out=base.parent/'Logs'/'Evolution'
opts=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
for path in sorted((base/'Evolution').glob('*.blend'),reverse=True):
    if opts and not any(x in path.stem for x in opts):continue
    bpy.ops.wm.open_mainfile(filepath=str(path),load_ui=False)
    sc=bpy.context.scene
    sc.render.engine='CYCLES'
    sc.cycles.samples=5
    sc.cycles.max_bounces=2
    sc.cycles.use_denoising=True
    sc.render.resolution_percentage=100
    sc.render.use_compositing=False
    sc.render.film_transparent=False
    sc.render.image_settings.file_format='PNG'
    sc.render.image_settings.color_mode='RGB'
    cam=sc.camera
    cam.data.type='ORTHO'
    sc.world=bpy.data.worlds.new('Slate')
    sc.world.use_nodes=True
    bg=next(n for n in sc.world.node_tree.nodes if n.type=='BACKGROUND')
    bg.inputs[0].default_value=(.028,.045,.078,1)
    for ob in sc.objects:
        if ob.type=='MESH' and ob not in sc.objects['Root'].children_recursive: ob.hide_render=True
    for view,pos in [('Hero', (14,19,17) if 'BM_' in path.stem else (-14,19,17)),('Deploy',(-11,17,19)),('Pursuit',(0,-27,7)),('Front',(0,25,0)),('Top',(0,0,25)),('Side',(25,0,0)),('Belly',(0,0,-25)),('Rear',(0,-25,0))]:
        if view!='Hero' and 'T5' not in path.stem and 'all' not in opts:continue
        sc.frame_set(40 if view=='Deploy' else 1)
        dg=bpy.context.evaluated_depsgraph_get()
        rot=(-Vector(pos)).to_track_quat('-Z','Y')
        cam.rotation_euler=rot.to_euler()
        inv=rot.inverted()
        points=[inv@(o.matrix_world@v.co) for obj in sc.objects['Root'].children_recursive if obj.type=='MESH' and not obj.hide_render for o in [obj.evaluated_get(dg)] for v in o.data.vertices]
        lo,hi=[Vector([fn(a) for a in zip(*points)]) for fn in (min,max)]
        cam.location=Vector(pos)+rot@((lo+hi)*.5)
        cam.data.ortho_scale=max((hi-lo).x,(hi-lo).y*1.5)*1.12
        sc.render.resolution_x,sc.render.resolution_y=(960,640) if view in ['Hero','Deploy'] else (480,320)
        sc.render.filepath=str(out/(path.stem+'_'+view+'.png'))
        bpy.ops.render.render(write_still=True)
