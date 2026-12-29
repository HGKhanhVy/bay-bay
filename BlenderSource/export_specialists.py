"""Run blender -b --factory-startup --disable-autoexec -P BlenderSource/export_specialists.py
Read the three original ships; bake modifiers, batch rigid parts and export in the fleet basis.
"""
from pathlib import Path
from collections import defaultdict
import bpy
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
OUT = HERE.parent / 'Assets' / '_Game'
# Preserve the signature colours with a small amount of team-coloured trim.
SHIPS = {
    'PhantomX': ('ST_03_PhantomX', {
        'MAT_Phantom_Cloak':'Pri', 'Nocturne':'Pri', 'Obsidian':'Pri',
        'Eclipse canopy':'Glass', 'ID inlay':'Team', 'Iris ceramic':'Sec',
        'Light trap':'Dark', 'Machined edge':'Metal', 'Vanadium':'Dark',
        'Phase focus':'Light', 'Phase light':'Light'}),
    'Seraph': ('SP_06_Seraph', {
        'Aquamarine canopy':'Glass', 'Blue titanium':'Dark', 'Brushed platinum':'Metal',
        'Deep seal':'Dark', 'Petrol ceramic':'Dark', 'Flux':'Light',
        'Frost enamel':'Team', 'Healing light':'Light', 'Ion blue':'Sec', 'Pearl armor':'Pri'}),
    'Inferno': ('BM_05_Inferno', {
        'Basalt':'Sec','Blued titanium':'Dark','Brushed lip':'Metal','Burnt sienna':'Pri',
        'Ember line':'Team','Graphite recess':'Sec','Heat source':'Light',
        'Ivory stripe':'Body','Milled steel':'Metal','Plasma white':'Light',
        'Polarized cobalt':'Glass','Rescue orange':'Pri'})
}
R = Matrix(((-1,0,0),(0,0,1),(0,1,0)))
def icon(sc, name, source):
    cam = sc.camera
    cam.location = (17,21,15)
    cam.rotation_euler = (-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type = 'ORTHO'
    inv = cam.rotation_euler.to_matrix().transposed()
    coords = [inv @ (ob.matrix_world @ v.co) for ob in source for v in ob.data.vertices]
    lo, hi = [Vector([fn(axis) for axis in zip(*coords)]) for fn in (min,max)]
    cam.location += inv.transposed() @ ((lo+hi)*.5)
    cam.data.ortho_scale = max((hi-lo).x,(hi-lo).y*4/3)*1.09
    sc.render.film_transparent = True
    sc.render.image_settings.color_mode = 'RGBA'
    sc.render.resolution_x, sc.render.resolution_y = 384,288
    sc.render.resolution_percentage = 100
    sc.render.use_compositing = False
    sc.cycles.samples = 12
    sc.render.filepath = str(OUT / 'Icons' / (name+'.png'))
    bpy.ops.render.render(write_still=True)

def export(name, blend, palette):
    bpy.ops.wm.open_mainfile(filepath=str(HERE / 'Fleet' / (blend+'.blend')))
    sc = bpy.context.scene
    root = sc.objects['Root']
    meshes = [ob for ob in root.children_recursive if ob.type=='MESH' and not ob.hide_render]
    icon(sc, name, meshes)
    bake(name, palette, root, meshes, OUT / 'Models' / ('Plane_'+name+'.fbx'))

def bake(name, palette, root, meshes, path, rigid=(), anchors=None):
    sc = bpy.context.scene
    dg = bpy.context.evaluated_depsgraph_get()
    groups = defaultdict(list)
    for ob in meshes:
        parent = ob
        while parent != root and not parent.animation_data and parent.name not in rigid:
            parent = parent.parent
        groups[parent].append(ob)
    top = bpy.data.objects.new('Plane_'+name, None)
    sc.collection.objects.link(top)
    output = [top]
    materials = {}
    def node(label, xyz, data=None, parent=top):
        old = bpy.data.objects.get(label)
        if old: old.name = 'Source_'+label
        o = bpy.data.objects.new(label, data)
        sc.collection.objects.link(o)
        o.parent = parent
        o.location = R @ Vector(xyz)
        output.append(o)
        return o
    moving = {}
    total = 0
    for part, objects in groups.items():
        pivot = part.matrix_world.translation
        label = 'Hull' if part == root else part.name
        if part.type == 'MESH' and label not in rigid:
            label = 'Wing_Rail_' + ('L' if pivot.x < 0 else 'R') + '_' + str(len(output))
        verts, tris, normals, indices, slots = [], [], [], [], []
        for obj in objects:
            ev = obj.evaluated_get(dg)
            m = ev.data
            offset = len(verts)
            verts.extend(R @ (ev.matrix_world @ v.co - pivot) for v in m.vertices)
            nmat = R @ ev.matrix_world.to_3x3().inverted().transposed()
            cn = m.corner_normals
            for tri in m.loop_triangles:
                key = palette[m.materials[tri.material_index].name.split(' | ')[-1]]
                key = name+'_'+key if key in ('Pri','Sec','Light') else key
                if key not in slots: slots.append(key)
                indices.append(slots.index(key))
                tris.append(tuple(offset+i for i in tri.vertices))
                normals.extend((nmat @ cn[i].vector).normalized() for i in tri.loops)
        me = bpy.data.meshes.new('Game_'+label)
        me.from_pydata(verts, [], tris)
        for key in slots:
            if key not in materials: materials[key] = bpy.data.materials.get(key) or bpy.data.materials.new(key)
            me.materials.append(materials[key])
        me.polygons.foreach_set('material_index', indices)
        me.shade_smooth()
        me.normals_split_custom_set(normals)
        me.update()
        total += len(tris)
        moving[label] = node(label, pivot, me)
    def marker(label, xyz, parent=None):
        if parent:
            mover = moving[parent]
            node(label, Vector(xyz)-R.transposed() @ mover.location, parent=mover)
        else:
            node(label,xyz)
    for o in list(root.children_recursive):
        if o.type != 'EMPTY': continue
        k, pos = o.name, o.matrix_world.translation
        if anchors and k in anchors:
            marker(k,pos,anchors[k])
        elif k.startswith(('Muzzle_', 'Wing_Trail_', 'Engine_Exhaust_', 'Disruptor_', 'Cluster_Drop_', 'Sanctuary_Origin')):
            marker(k,pos)
        elif k.startswith('Pulse_'): marker('Muzzle_'+k[-1],pos)
        elif k=='Light_Pulse_Origin': marker('Muzzle_C',pos)
        elif k.startswith('Drone_Beam_'): marker(k,pos,'Repair_Drone_'+('Left' if k.endswith('L') else 'Right'))
        elif k.startswith('Missile_Launch_'): marker(k,pos,'Missile_Pod_'+('Left' if k.endswith('L') else 'Right'))
        elif k.startswith('Thrust_Rear.'): marker('Engine_Exhaust_'+k[-1],pos)
    for s, tag in [(-1,'L'),(1,'R')]:
        if name=='Inferno': marker('Wing_Trail_'+tag,(s*4.37,-1.12,-1.38),'Wing_Plane_3_'+tag)
        if name=='Seraph': marker('Wing_Trail_'+tag,(s*6.75,-1.55,.36),'Wing_Segment_'+tag)
    bpy.ops.object.select_all(action='DESELECT')
    for ob in output: ob.select_set(True)
    bpy.context.view_layer.objects.active = top
    bpy.context.view_layer.update()
    print('GAME',name,total,list(materials),[o.name for o in output],flush=True)
    assert any(o.name.startswith('Muzzle_') for o in output)
    assert 'FINISHED' in bpy.ops.export_scene.fbx(filepath=str(path),
        use_selection=True,object_types={'EMPTY','MESH'},apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',axis_up='Y',use_space_transform=False,bake_anim=False,
        add_leaf_bones=False,use_triangles=True)
    return total, list(materials)

if __name__ == '__main__':
    for ship, (source, colors) in SHIPS.items():
        export(ship,source,colors)
