"""Validate exported static FBX with Blender 5.3's independent importer."""
import bpy,json,sys
from pathlib import Path
from mathutils import Vector

def inspect(path):
    spec=json.loads(path.read_text(encoding='utf8'))
    canonical=None
    for lod,total in enumerate(spec['tris']):
        fbx=path.with_name(path.stem+f'_LOD{lod}.fbx')
        bpy.ops.wm.read_factory_settings(use_empty=True)
        assert 'FINISHED' in bpy.ops.wm.fbx_import(filepath=str(fbx.resolve()),use_anim=False)
        nodes={o.name:o for o in bpy.context.scene.objects}
        expected={k:d['parent'] for k,d in spec['parts'].items()}
        expected.update(spec['markers'])
        missing=set(expected)-nodes.keys()
        assert not missing,(fbx.name,missing)
        for n,p in expected.items():
            assert nodes[n].parent and nodes[n].parent.name==p,(fbx.name,n,p)
        tris=sum(len(o.data.loop_triangles) for o in nodes.values() if o.type=='MESH')
        assert tris==total,(fbx.name,tris,total)
        inv=nodes['Root'].matrix_world.inverted()
        points={k:inv@nodes[k].matrix_world.translation for k in expected}
        if canonical is None:
            canonical=points
            assert (points['Forward'].normalized()-Vector((0,0,1))).length<.001,(fbx.name,points['Forward'])
        for k,v in points.items():
            assert (v-canonical[k]).length<.001,(fbx.name,k,v,canonical[k])
        for k,item in spec['parts'].items():
            x,y,z=item['rest']
            assert (nodes[k].location-Vector((-x,z,y))).length<.002,(fbx.name,k,nodes[k].location,(x,y,z))
    assert len(spec['tris'])==3,path
    print('FBX OK',path.stem,flush=True)

if __name__=='__main__':
    if not bpy.app.background or '--' not in sys.argv:
        raise RuntimeError('Use background Blender and --')
    files=[]
    for item in sys.argv[sys.argv.index('--')+1:]:
        p=Path(item)
        files.extend(sorted(p.rglob('*.json')) if p.is_dir() else [p])
    assert files
    for path in files:inspect(path)
    print('FBX PASS',3*len(files))
