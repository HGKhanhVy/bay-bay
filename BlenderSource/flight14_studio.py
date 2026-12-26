"""Render the three saved aircraft together in a clean background Blender process."""
import bpy
from pathlib import Path
from mathutils import Vector
from math import radians
if not bpy.app.background:
    raise RuntimeError('Run in background')
base = Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.name="Bay Bay | Flight 14"
for name, p in [('IX_12_Kite',(15,1,0)),('HF_13_Anvil',(0,-2,0)),('SP_14_Mirage',(-16,1,0))]:
    with bpy.data.libraries.load(str(base/'Flight14'/(name+'.blend'))) as (source,dest):
        dest.collections=[name]
    col=dest.collections[0]
    scene.collection.children.link(col)
    root=next(o for o in col.objects if not o.parent)
    root.location=p
    root.rotation_euler.z=radians(28)

def aim(obj,xyz,target=(0,0,0)):
    scene.collection.objects.link(obj)
    obj.location=xyz
    obj.rotation_euler=(Vector(target)-Vector(xyz)).to_track_quat('-Z','Y').to_euler()
for x in [-16,0,16]:
    for dx,y,z,w,rgb in [(7,6,15,2700,(1,.91,.82)),(-4,-10,9,3700,(.55,.75,1)),(-6,10,4,1200,(.86,.89,1))]:
        lamp=bpy.data.lights.new('Bank','AREA')
        lamp.energy=w
        lamp.size=11
        lamp.color=rgb
        aim(bpy.data.objects.new('Softbox',lamp),(x+dx,y,z),(x,0,0))
camera=bpy.data.objects.new('Flight',bpy.data.cameras.new('Catalogue'))
aim(camera,(0,33,44),(0,-1,0))
camera.data.type='ORTHO'
camera.data.ortho_scale=49
scene.camera=camera
bpy.ops.mesh.primitive_plane_add(size=160,location=(0,0,-4.8))
mat=bpy.data.materials.new("Slate")
mat.diffuse_color=(.023,.038,.066,1)
mat.roughness=.85
bpy.context.object.data.materials.append(mat)
scene.world=bpy.data.worlds.new('Blue hour')
scene.world.color=(.25,.31,.42)
scene.render.engine='CYCLES'
scene.cycles.samples=12
scene.cycles.max_bounces=2
scene.cycles.use_denoising=True
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.render.resolution_x=1920
scene.render.resolution_y=800
scene.render.resolution_percentage=100
scene.render.filepath=str(base.parent/'Logs/Art14/Fleet.png')
bpy.ops.render.render(write_still=True)
