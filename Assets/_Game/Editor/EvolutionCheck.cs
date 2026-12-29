using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BayBay.EditorTools
{
    public static class EvolutionCheck
    {
        [MenuItem("BayBay/Validate aircraft evolution")]
        public static void Validate()
        {
            foreach (var id in new[] { "XichUng","SaoBang","ThietGiap","Mirage","PhantomX", "Seraph", "Inferno" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Plane_{id}.prefab");
                var template = prefab.GetComponent<PlaneController>().visual;
                Vector3 compactSize = default;
                for (int i = 1; i <= AircraftEvolution.MaxStage(id); ++i)
                {
                    void Check(bool ok, string what)
                    {
                        if (!ok) throw new System.Exception($"Evolution {id} T{i} failed: {what}");
                    }
                    var visual = Object.Instantiate(template);
                    try
                    {
                        Check(AircraftEvolution.Apply(visual, id, i) == (i > 1), "model");
                        Check(visual.Find("Model").localScale == template.Find("Model").localScale, "scale");
                        var parts = visual.GetComponentsInChildren<Transform>(true);
                        var muzzles = parts.Where(p => p.name.StartsWith("Muzzle_")).ToArray();
                        var jets = parts.Where(p => p.name.StartsWith("Engine_Exhaust")).ToArray();
                        Check(muzzles.Length == (id=="Seraph"?1:2) && muzzles.All(p => p.position.z > 0), "muzzle");
                        int jetsExpected=id switch { "ThietGiap"=>4, "SaoBang" or "Inferno"=>3, "Mirage"=>1, _=>2 };
                        Check(jets.Length == jetsExpected && jets.All(p => p.position.z < 0), "jet");
                        Check(parts.Single(p => p.name=="Wing_Trail_L").position.x < 0, "port");
                        Check(parts.Single(p => p.name=="Wing_Trail_R").position.x > 0, "starboard");
                        var materials = visual.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).ToArray();
                        Check(materials.All(m => m && m.shader.name=="BayBay/Toon") &&
                            materials.Any(m=>m.name==id+"_Light" || m.name=="Glow" || m.name=="Glow_Blue"), "materials");
                        var meshes = visual.GetComponentsInChildren<MeshFilter>().Select(m=>m.sharedMesh).ToArray();
                        Check(meshes.All(m=>m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)), "normals");
                        var triangles = meshes.Sum(m => Enumerable.Range(0,m.subMeshCount).Sum(j=>(int)m.GetIndexCount(j)/3));
                        Debug.Log($"FORM {id} T{i} {triangles} triangles");
                        if (id=="Inferno")
                        {
                            // All stages must retain the compact hull with the wing stack stowed.
                            var renderers = visual.Find("Model").GetComponentsInChildren<MeshRenderer>();
                            var bounds = renderers[0].bounds;
                            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                            if(i==1) compactSize = bounds.size;
                            Check(bounds.size.x < .56f * bounds.size.z &&
                                (bounds.size-compactSize).magnitude < .015f * compactSize.z,
                                $"compact cruise silhouette {bounds.size} vs {compactSize}");
                            Check(parts.Count(p=>p.name.StartsWith("Wing_Plane_"))==6, "telescoping wing panels");
                        }
                        if (i==1) continue;
                        Check(triangles>=15000 && triangles<=30000,"triangle budget");
                        var rig = SpecialistRig.Find(visual,AircraftEvolution.Sweep(id,i));
                        Check(rig!=null,"animation rig");
                        var pos = parts.Select(p=>p.localPosition).ToArray();
                        var rot = parts.Select(p=>p.localRotation).ToArray();
                        rig.PreviewDeployment(true);
                        bool Moved(int j)=>Vector3.Distance(parts[j].localPosition,pos[j])>.001f || Quaternion.Angle(parts[j].localRotation,rot[j])>.1f;
                        Check(Enumerable.Range(0,parts.Length).Any(Moved),"static deployment");
                        if(i>=4 && AircraftEvolution.MaxStage(id)==5)
                        {
                            string prefix=id=="Seraph"?"Choir":id=="Inferno"?"CinderRack":"Eclipse";
                            int expected=id=="Seraph"?(i==4?6:10):id=="PhantomX" && i==4?2:4;
                            Check(Enumerable.Range(0,parts.Length).Count(j=>parts[j].name.StartsWith(prefix)&&Moved(j))==expected,"deploy");
                        }
                        if(i==4 && AircraftEvolution.MaxStage(id)==4)
                        {
                            var (prefix,expected)=id switch {
                                "XichUng"=>("Talon",6), "SaoBang"=>("Corona_",8),
                                "ThietGiap"=>("Pavise_",2), _=>("Orrery_",2) };
                            Check(Enumerable.Range(0,parts.Length).Count(j=>parts[j].name.StartsWith(prefix)&&Moved(j))==expected,"deploy");
                        }
                        rig.PreviewDeployment(false);
                        Check(!Enumerable.Range(0,parts.Length).Any(Moved),"retract");
                        if (i==4 && id=="ThietGiap")
                        {
                            rig.GuardPlate(-1,1);
                            rig.Animate(1,0);
                            Check(Moved(System.Array.FindIndex(parts,p=>p.name=="Pavise_L")) &&
                                !Moved(System.Array.FindIndex(parts,p=>p.name=="Pavise_R")),"port shield");
                        }
                    }
                    finally { Object.DestroyImmediate(visual.gameObject); }
                }
            }
            if(AircraftEvolution.Stage("Mirage",5)!=1 || AircraftEvolution.Stage("Seraph",6)!=1 || AircraftEvolution.Stage("Kite",3)!=1)
                throw new System.Exception("Invalid form fallback");
            Debug.Log("EVOLUTION CHECK COMPLETE");
        }

        public static void BuildTest()
        {
            Validate();
            ProjectBuilder.BuildTest();
        }
    }
}
