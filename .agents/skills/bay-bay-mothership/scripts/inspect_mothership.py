"""Read-only checks on a SKY BANG mothership. Run via background Blender."""
import argparse
import json
from pathlib import Path
import sys
import bmesh
import bpy
from mathutils import Vector

def audit(path, args):
    bpy.ops.wm.open_mainfile(filepath=str(path.resolve()), load_ui=False, use_scripts=False)
    sc = bpy.context.scene
    sc.frame_set(1)
    root = sc.objects.get('Root')
    if not root:
        raise ValueError(f'{path} missing Root')
    errors = []
    def check(ok, message):
        if not ok:
            errors.append(message)
    check(sc.unit_settings.system == 'METRIC' and abs(sc.unit_settings.scale_length-1)<1e-6, 'expected metres')
    nodes = {o.name:o for o in root.children_recursive}
    for key in ['Hull','Core','Weak_Core','Camera_Target','Forward']:
        check(key in nodes, 'missing '+key)
    if 'Forward' in nodes:
        check(nodes['Forward'].matrix_world.translation.y>0,'forward should point along +Y')
    verts, counts, sockets = [], {}, {}
    dg = bpy.context.evaluated_depsgraph_get()
    for name,o in nodes.items():
        check(not (name[-4:-3]=='.' and name[-3:].isdigit()),name+' ambiguous suffix')
        check((o.scale-Vector((1,1,1))).length<1e-4, name+' unapplied scale')
        if o.type=='EMPTY':
            sockets[name]=o.parent.name
            if name.startswith('Weak_'):
                check(name[5:]==o.parent.name,name+' invalid weak point owner')
            if name.startswith(('Muzzle_','Missile_','Launch_','FX_','Exhaust_')):
                check(o.parent!=root,name+' unattached socket')
            continue
        if o.type!='MESH' or o.hide_render or name.startswith('Collider'):
            continue
        ob=o.evaluated_get(dg)
        me=ob.to_mesh()
        bm=bmesh.new()
        try:
            me.calc_loop_triangles()
            counts[name]=len(me.loop_triangles)
            verts.extend(ob.matrix_world @ v.co for v in me.vertices)
            bm.from_mesh(me)
            check(all(e.is_manifold for e in bm.edges),name+' non-manifold edge')
            check(all(v.link_faces for v in bm.verts),name+' loose vertex')
            check(all(f.calc_area()>1e-10 for f in bm.faces),name+' zero area')
            check(len(me.materials)>0 and all(me.materials),name+' missing material')
        finally:
            bm.free()
            ob.to_mesh_clear()
    if not verts:
        raise ValueError(f'{path} empty ship')
    size=[max(a)-min(a) for a in zip(*verts)]
    check(any(n.startswith('Weak_') for n in sockets),'no weak points')
    check(any(n.startswith(('Launch_','FX_','Muzzle_','Laser_')) for n in sockets),'no FX sockets')
    if 'Goliath' in path.stem:
        for side in 'LR':
            for prefix in ['Turret_Main','Barrels_Main','Hangar_Deck','Shutter_']:
                check(prefix+side in nodes,'missing '+prefix+side)
            check(sockets.get('Muzzle_Main'+side+'_0')=='Barrels_Main'+side,'bad muzzle '+side)
    def snapshot():
        return {n:o.matrix_local.copy() for n,o in nodes.items()}
    rest=snapshot()
    def changed():
        return [n for n,m in snapshot().items() if max(abs(a-b) for r,t in zip(m,rest[n]) for a,b in zip(r,t))>1e-4]
    sc.frame_set(args.attack)
    moved=changed()
    check(bool(moved),'no animated joints at attack')
    sc.frame_set(sc.frame_end)
    check(not changed(),'incomplete return to rest')
    manifest=path.with_suffix('.json')
    if manifest.exists():
        data=json.loads(manifest.read_text(encoding='utf8'))
        check(data['tris'][0]==sum(counts.values()),'LOD0 triangle mismatch')
        check(all(abs(x-y)<.01 for x,y in zip(data['dimensions'],size)),'bounds mismatch')
        for n,p in data['parts'].items():
            check(n in nodes and nodes[n].parent.name==p['parent'],n+' missing or wrong parent')
            if any(p['turn']) or any(p['shift']):
                check(n in moved,n+' expected motion')
        for n,p in data['markers'].items():
            check(sockets.get(n)==p,n+' socket mismatch')
    if args.lods:
        check(manifest.exists(),'manifest required for LOD checks')
        if manifest.exists():
            tris=data['tris']
            check(len(tris)==3 and tris[0]>tris[1]>tris[2]>0,'expected three decreasing LOD counts')
        for j in range(3):
            p=path.with_name(path.stem+'_LOD'+str(j)+'.fbx')
            check(p.exists() and p.stat().st_size>1024,'missing '+p.name)
    print('MOTHERSHIP',json.dumps(dict(file=path.name,width_length_height_m=[round(x,3) for x in size],
        triangles=sum(counts.values()),meshes=len(counts),sockets=len(sockets),moving=moved,errors=errors)),flush=True)
    if args.views:
        out=args.views.resolve() / path.stem
        out.mkdir(parents=True,exist_ok=True)
        cam=sc.camera
        if not cam:
            raise ValueError('studio camera missing')
        sc.render.resolution_x,sc.render.resolution_y=640,432
        sc.render.resolution_percentage=100
        sc.render.image_settings.file_format='PNG'
        for label,d in [('front',(0,1,0)),('rear',(0,-1,0)),('side',(1,0,0)),('belly',(0,0,-1)),('top',(0,0,1)),('attack',(.86,1.45,.66))]:
            sc.frame_set(args.attack if label=='attack' else 1)
            cam.data.type='ORTHO'
            q=(-Vector(d)).to_track_quat('-Z','Y')
            pts=[q.inverted()@(o.matrix_world@Vector(v)) for o in nodes.values() if o.name in counts for v in o.bound_box]
            lo,hi=[Vector([f(a) for a in zip(*pts)]) for f in (min,max)]
            cam.rotation_euler=q.to_euler()
            cam.location=q@((hi+lo)*.5+Vector((0,0,900)))
            cam.data.clip_end=3000
            cam.data.ortho_scale=1.09*max((hi-lo).x,(hi-lo).y*640/432)
            sc.render.filepath=str(out/(label+'.png'))
            bpy.ops.render.render(write_still=True)
    return not errors

if __name__=='__main__':
    if not bpy.app.background or '--' not in sys.argv:
        raise RuntimeError('Background Blender with -- required')
    parser=argparse.ArgumentParser()
    parser.add_argument('files',type=Path,nargs='+')
    parser.add_argument('--attack',type=int,default=32)
    parser.add_argument('--lods',action='store_true')
    parser.add_argument('--views',type=Path)
    args=parser.parse_args(sys.argv[sys.argv.index('--')+1:])
    paths=[p.resolve() for item in args.files for p in (sorted(item.rglob('*.blend')) if item.is_dir() else [item])]
    if not paths or not all([audit(p,args) for p in paths]):
        raise RuntimeError('Missing input or failed mothership checks')
    print('MOTHERSHIP PASS',len(paths))
