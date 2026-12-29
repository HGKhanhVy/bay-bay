using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BayBay.EditorTools
{
    /// Ghép 3 mức chi tiết của từng boss (Blender: BlenderSource/goliath_boss.py, fleet_bosses.py) thành một prefab. Mỗi khớp giữ cả 3 lưới nên chỉ cần xoay một cây khớp.
    public static class BossImport
    {
        const string Dir = "Assets/_Game/Models/Boss/";
        static readonly string[] Names = { "Goliath", "Leviathan", "Hydra", "Tempest", "Aegis", "HiveQueen", "Kraken", "Eclipse", "Chronos", "Ragnarok", "Archangel", "Abyss", "Oblivion", "Omega" };
        static string Prefab(string n) => $"Assets/_Game/Prefabs/Boss_{n}.prefab";

        [MenuItem("BayBay/Import 14 boss")]
        public static void All() { AssetDatabase.Refresh(); foreach (var n in Names) Import(n); }

        /// Đóng mỗi boss (mức chi tiết cao nhất) thành một gói cho bộ sưu tập trong game, đặt cạnh bản build nên không nằm trong tệp tải ban đầu.
        public static bool Bundles(string dir, BuildTarget target)
        {
            string tmp = "Temp/BossBundles-" + target; Directory.CreateDirectory(tmp);
            var made = BuildPipeline.BuildAssetBundles(tmp, Names.Select(n => new AssetBundleBuild
            {
                assetBundleName = n.ToLowerInvariant(), assetNames = new[] { Dir + n + "_LOD0.fbx", Dir + n + "_LOD0.mat" }, addressableNames = new[] { "model", "skin" }
            }).ToArray(), BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode, target);
            if (!made || made.GetAllAssetBundles().Length != Names.Length) return false;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir); long bytes = 0;
            foreach (var n in made.GetAllAssetBundles()) { File.Copy(Path.Combine(tmp, n), Path.Combine(dir, n)); bytes += new FileInfo(Path.Combine(dir, n)).Length; }
            Debug.Log($"BAYBAY boss bundles {Names.Length} files, {bytes >> 20} MB");
            return true;
        }

        static void Import(string boss)
        {
            var mats = new Material[3]; var src = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                string tex = Dir + $"{boss}_LOD{i}.png", fbx = Dir + $"{boss}_LOD{i}.fbx", mat = Dir + $"{boss}_LOD{i}.mat";
                var t = (TextureImporter)AssetImporter.GetAtPath(tex);
                t.alphaIsTransparency = false; t.mipmapEnabled = true; t.anisoLevel = 4; t.maxTextureSize = 4096 >> i;
                t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "WebGL", overridden = true, maxTextureSize = 2048 >> i, format = TextureImporterFormat.DXT5Crunched, compressionQuality = 60 });
                t.SaveAndReimport();
                var m = (ModelImporter)AssetImporter.GetAtPath(fbx);
                m.importAnimation = false; m.animationType = ModelImporterAnimationType.None; m.importCameras = m.importLights = false; m.materialImportMode = ModelImporterMaterialImportMode.None;
                m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.None; m.SaveAndReimport();
                mats[i] = AssetDatabase.LoadAssetAtPath<Material>(mat);
                if (!mats[i]) AssetDatabase.CreateAsset(mats[i] = new Material(Shader.Find("BayBay/BossToon")), mat);
                mats[i].shader = Shader.Find("BayBay/BossToon"); mats[i].SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex)); mats[i].enableInstancing = true; EditorUtility.SetDirty(mats[i]);
                src[i] = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            }
            var go = Object.Instantiate(src[0]); go.name = "Boss_" + boss;
            var lods = new Renderer[3][];
            var joints = go.GetComponentsInChildren<MeshFilter>().ToArray();
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mats[0];
            lods[0] = go.GetComponentsInChildren<Renderer>();
            for (int i = 1; i < 3; i++)
            {
                var from = src[i].GetComponentsInChildren<MeshFilter>().ToDictionary(f => f.name);
                lods[i] = joints.Where(j => from.ContainsKey(j.name)).Select(j =>
                {
                    var c = new GameObject($"{j.name}_LOD{i}"); c.transform.SetParent(j.transform, false);
                    c.AddComponent<MeshFilter>().sharedMesh = from[j.name].sharedMesh; var r = c.AddComponent<MeshRenderer>(); r.sharedMaterial = mats[i]; return (Renderer)r;
                }).ToArray();
            }
            var g = go.AddComponent<LODGroup>();
            g.SetLODs(new[] { new LOD(.45f, lods[0]), new LOD(.18f, lods[1]), new LOD(.01f, lods[2]) }); g.RecalculateBounds();
            PrefabUtility.SaveAsPrefabAsset(go, Prefab(boss)); Object.DestroyImmediate(go); AssetDatabase.SaveAssets();
            Debug.Log("BOSS prefab ok " + boss + " joints=" + joints.Length);
        }

        /// Chụp prefab bằng chính shader của game: -executeMethod BayBay.EditorTools.BossImport.Shot -out <thư mục>
        public static void Shot()
        {
            All();
            var args = System.Environment.GetCommandLineArgs(); string dir = args[System.Array.IndexOf(args, "-out") + 1];
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            var cam = new GameObject("c").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.25f, .55f, .95f); cam.farClipPlane = 5000; cam.fieldOfView = 20;
            var rt = new RenderTexture(960, 640, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
            foreach (var n in Names)
            {
                var b = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab(n)));
                var box = b.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
                Debug.Log($"BOSS {n} forward={b.GetComponentsInChildren<Transform>().First(x => x.name == "Forward").position} bounds={box}");
                var clear = new MaterialPropertyBlock(); clear.SetFloat("_Fog", 0); foreach (var r in b.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(clear);   // ảnh kiểm tra màu, bỏ sương
                var lg = b.GetComponent<LODGroup>();
                for (int i = 0; i < 4; i++)
                {
                    var d = (n == "Abyss" ? new Vector3(-1, .2f, .3f) : new Vector3(i == 3 ? .7f : -.7f, .3f, i == 3 ? -1 : 1)).normalized;
                    cam.transform.position = box.center + d * box.extents.magnitude * 4.6f; cam.transform.LookAt(box.center); lg.ForceLOD(i % 3); cam.Render();
                    RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); File.WriteAllBytes(Path.Combine(dir, $"{n}_{i}.png"), t.EncodeToPNG()); Object.DestroyImmediate(t);
                }
                Object.DestroyImmediate(b);
            }
            Debug.Log("BOSS shots done");
        }
    }
}
