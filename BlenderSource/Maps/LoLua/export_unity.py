"""blender -b SKY_BANG_06_LoLua.blend -P export_unity.py
Triangle soup, grouped by physical behaviour. Material ID stored in vertex alpha.
"""
from pathlib import Path
from collections import defaultdict
import bpy, struct
from mathutils import Vector
from mathutils.kdtree import KDTree
D=Path(__file__).resolve().parent
out=D.parents[2]/"Assets/_Game/Resources/FreeFlight/Caldera.bytes"
chunks=defaultdict(bytearray)
# Convert Z up to Y up. Reflection reverses winding convention (Unity CW).
dg=bpy.context.evaluated_depsgraph_get()
def classify(o):
    n=o.name
    group=o.users_collection[0].name[:2]
    if group=='07':return 'Scenery'
    if n.startswith(('Spray','Fountain','Jet','Wave','Incandescent thread')):return None
    if n.startswith('Lava fall'):
        i=int(n.split('.')[1]) if '.' in n else 0
        return 'Fall'+str(i)
    if n.startswith(('Magma','Lava vein')):return 'Vein'
    if n.startswith(('Lichen','Light','Safe heading','Rail groove','Strip window')):return 'Trim'
    if any(m and m.name.startswith('Magma') for m in o.data.materials):return 'Melt'
    return 'Rock'
objects=[(o.evaluated_get(dg),classify(o)) for o in bpy.context.scene.objects if o.type=='MESH' and int(o.users_collection[0].name[:2])<90]
hot=[o.matrix_world@v.co for o,k in objects if k=='Melt' or (k or '').startswith('Fall') for v in o.data.vertices]
tree=KDTree(len(hot))
for i,p in enumerate(hot):tree.insert(p,i)
tree.balance()
sun=Vector((-.86,.42,.41)).normalized()
pack=struct.Struct('<fffBBBB').pack
for o,k in objects:
    if not k:continue
    me=o.data
    pos=[o.matrix_world@v.co for v in me.vertices]
    for tri in me.loop_triangles:
        if tri.area<.000001:continue
        a,b,c=[pos[i] for i in tri.vertices]
        normal=(b-a).cross(c-a).normalized()
        mat=me.materials[tri.material_index]
        col=mat.diffuse_color
        light=max(0,normal.dot(sun))
        fill=max(0,normal.z)
        fiery=max(0,-normal.z)
        glow=mat.name.startswith(('Pilot','Safe','Wake','Incandescent','Ejecta','Flow'))
        kind=1 if k=='Melt' else 2 if k.startswith('Fall') else 3 if k=='Vein' or glow else 4 if mat.name.startswith('Saffron') else 5 if k=='Scenery' else 0
        for v in [a,b,c]:
            h=max(0,1-tree.find(v)[2]/22)**2
            rgb=(col[0]*(.65+1.95*light+.35*fill)+.43*h+.054*fiery,
                 col[1]*(.65+.73*light+.28*fill)+.049*h,
                 col[2]*(.83+.29*light+.22*fill)+.008*h)
            if glow or kind in (3,5):rgb=col
            chunks[k]+=pack(v.x,v.z+140,v.y,*(round(min(1,x**(1/2.2))*255) for x in rgb[:3]),kind)
with out.open('wb') as f:
    f.write(b'LL01'+struct.pack('<i',len(chunks)))
    for k,b in chunks.items():
        print(k,len(b)//48)
        f.write(struct.pack('<B',len(k))+k.encode()+struct.pack('<i',len(b)//16)+b)
