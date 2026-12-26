"""Run only in an isolated Blender process. Never writes to an aircraft file."""
import json
import sys
from pathlib import Path
import bpy
import bmesh

if not bpy.app.background or "--" not in sys.argv:
    raise RuntimeError("Use Blender -b --factory-startup --disable-autoexec -P inspect_airframe.py -- file.blend ...")

def audit(path):
    bpy.ops.wm.open_mainfile(filepath=str(path.resolve()), load_ui=False, use_scripts=False)
    scene = bpy.context.scene
    deps = bpy.context.evaluated_depsgraph_get()
    root = scene.objects.get("Root")
    if not root:
        raise ValueError(f"{path} missing Root")
    objects = list(root.children_recursive)
    vertices, issues, sockets, groups = [], [], {}, {}
    for obj in objects:
        if obj.type == 'EMPTY':
            sockets[obj.name] = obj.parent.name
            continue
        if obj.type != 'MESH' or obj.hide_render or obj.name.startswith('Collider'):
            continue
        evaluated = obj.evaluated_get(deps)
        mesh = evaluated.to_mesh()
        try:
            vertices.extend(evaluated.matrix_world @ v.co for v in mesh.vertices)
            mesh.calc_loop_triangles()
            name = obj.parent.name
            groups[name] = groups.get(name, 0) + len(mesh.loop_triangles)
            bm = bmesh.new()
            bm.from_mesh(mesh)
            if any(not edge.is_manifold for edge in bm.edges):
                issues.append([obj.name, "open or non-manifold edges"])
            if any(not v.link_faces for v in bm.verts):
                issues.append([obj.name, "loose vertices"])
            bm.free()
            if not mesh.materials or any(not m for m in mesh.materials):
                issues.append([obj.name, "missing material"])
        finally:
            evaluated.to_mesh_clear()
    if not vertices:
        raise ValueError(f"{path} has no renderable mesh under Root")
    span = [round((max(v)-min(v))*scene.unit_settings.scale_length, 3) for v in zip(*vertices)]
    count = sum(groups.values())
    if not 15000 <= count <= 30000:
        issues.append(["LOD0", "outside 15-30k target"])
    print("AIRFRAME", json.dumps(dict(file=path.name, width_length_height_m=span,
          triangles=count, groups=groups, parents=sockets, issues=issues)), flush=True)

for name in sys.argv[sys.argv.index("--")+1:]:
    audit(Path(name))
