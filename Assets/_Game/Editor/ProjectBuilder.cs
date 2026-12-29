using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BayBay.EditorTools
{
    /// Dựng toàn bộ nội dung từ FBX: cấu hình URP, vật liệu, dữ liệu máy bay, prefab và scene.
    /// Dữ liệu máy bay/GameConfig đã có thì giữ nguyên chỉ số bạn chỉnh; prefab và scene bị dựng lại.
    public static class ProjectBuilder
    {
        const string Root = "Assets/_Game/";
        const string ScenePath = Root + "Scenes/Arena.unity";
        static readonly Dictionary<string, Material> mats = new();

        // Góc phần tư trên bên trái của bản đồ, ba phần còn lại đối xứng. # vách đá, C thùng tiếp tế, ~ mây. Mỗi ô 16x16 đơn vị.
        static readonly string[] Map =
        {
            "###........##.................",
            "##..........#..~..............",
            "#......#..C....##.#......C....",
            "......##......##..#...~.......",
            "......#....~...............#..",
            ".....#..........C...~.........",
            ".....#....##.........###......",
            "..........##...##..####....~..",
            ".............~.............C..",
            "....~..C......................",
        };

        [MenuItem("BayBay/Rebuild prefabs + scene")]
        public static void RebuildMenu()
        {
            if (EditorUtility.DisplayDialog("Bay Bay", "Dựng lại prefab và scene Arena? Chỉnh sửa tay trong scene/prefab sẽ mất.", "Dựng lại", "Hủy")) Rebuild();
        }

        public static void Rebuild()
        {
            foreach (var d in new[] { "Materials", "Data", "Prefabs", "Scenes", "Settings" }) Directory.CreateDirectory(Root + d);
            AssetDatabase.Refresh();
            Settings(); Materials(); ImportModels();
            var cfg = Data();
            BuildScene(cfg);
            AssetDatabase.SaveAssets();
            Debug.Log("BAYBAY rebuild done");
        }

        static T Asset<T>(string path, System.Func<T> make, out bool created) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            created = !a;
            if (created) { a = make(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        static void Settings()
        {
            var rd = Asset(Root + "Settings/URP_Renderer.asset", ScriptableObject.CreateInstance<UniversalRendererData>, out _);
            rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            EditorUtility.SetDirty(rd);
            var rp = Asset(Root + "Settings/URP_Asset.asset", () => UniversalRenderPipelineAsset.Create(rd), out _);
            rp.supportsCameraDepthTexture = false; rp.supportsHDR = true; rp.msaaSampleCount = 4;
            var so = new SerializedObject(rp); so.FindProperty("m_MainLightShadowsSupported").boolValue = false; so.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = rp;
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = rp; }

            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            tm.FindProperty("layers").GetArrayElementAtIndex(Damageable.ObstacleLayer).stringValue = "Obstacle"; tm.ApplyModifiedPropertiesWithoutUndo();

            PlayerSettings.productName = "Bay Bay"; PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true;
        }

        static Material Mat(string name, string shader, System.Action<Material> set)
        {
            var m = Asset(Root + $"Materials/{name}.mat", () => new Material(Shader.Find(shader)), out bool created);
            if (created) { set(m); m.enableInstancing = true; EditorUtility.SetDirty(m); }
            return mats[name] = m;
        }

        static Material Toon(string name, string hex, float spec = .35f, float gloss = 50, float glow = 0) => Mat(name, "BayBay/Toon", m =>
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            m.SetColor("_BaseColor", glow > 0 ? Color.black : c); m.SetFloat("_Spec", glow > 0 ? 0 : spec); m.SetFloat("_Gloss", gloss);
            m.SetColor("_Emission", c.linear * glow);
        });

        static void Materials()
        {
            Toon("Team_Blue", "2F7BFF"); Toon("Team_Red", "FF4A2E");
            Toon("Glow_Blue", "4FC3FF", 0, 50, 3.2f); Toon("Glow_Red", "FF6A2A", 0, 50, 3.2f); Toon("Glow", "59E0FF", 0, 50, 2);
            Toon("Body", "D5DAE6"); Toon("Dark", "272B3A", .25f, 30); Toon("Metal", "C4CBDA", .9f, 40); Toon("Glass", "141B30", 1.6f, 140);
            Toon("Accent", "FFB82E"); Toon("Wood", "B8763C", .1f); Toon("Grass", "5FBF5A"); Toon("Sand", "E8D09A", .1f);
            Mat("Rock", "BayBay/Rock", _ => { }); Mat("Sky", "BayBay/Sky", _ => { });
            // Màu sơn từng máy bay: <tên>_Pri là màu chính, _Sec là màu phụ
            foreach (var (n, a, b) in new[] { ("Falcon", "C62828", "20232B"), ("SaoBang", "E9EEF5", "1F5FD0"), ("ThietGiap", "6E7F3A", "D9A441"), ("UngNhan", "4A5072", "8C5BE8"), ("OngTho", "FFC21A", "2B2F3A"), ("BoNgua", "2FA84F", "C8F04A"), ("CuDem", "33385A", "7A58DC"), ("CaMap", "2C8FA5", "E6EDF0") })
            { Toon(n + "_Pri", a); Toon(n + "_Sec", b); }
            foreach (var (n, a, b, l, k) in new[] { ("PhantomX", "17151F", "6427A8", "C060FF", 2f), ("Seraph", "EDF2F7", "35C9ED", "A4FFE9", 2f), ("Inferno", "E85D17", "282A30", "FFCB59", 2f) })
            { Toon(n + "_Pri", a); Toon(n + "_Sec", b); Toon(n + "_Light", l, 0, 50, k); }
            Toon("Ivory14","FFF1D1"); Toon("Amber14","F49612",1.35f,105);
            Toon("Petrol14","095061",1.4f,120); Toon("Berry14","731739");
            Toon("Rose14","FF439B",0,50,2.3f);
            foreach (var (id, paint, trim, light) in new[] {
                ("Kite","32D7C5","E4F60A","FFDF31"), ("Anvil","2444AD","CB723E","38C6FF"),
                ("Mirage","EE2573","F0BC79","FFAF36") })
            {
                Toon(id+"_Pri",paint); Toon(id+"_Sec",trim,.72f,55);
                Toon(id+"_Light",light,0,50,2.3f);
            }
            Mat("Cloud", "BayBay/Cloud", _ => { });
            Mat("FxGlow", "BayBay/Glow", _ => { });
            Mat("FxSmoke", "BayBay/Glow", m => { m.SetFloat("_Dst", 10); m.SetFloat("_Boost", 1); m.renderQueue = 3005; });
            Mat("FxRing", "BayBay/Glow", m => { m.SetFloat("_Mode", 1); m.SetFloat("_Boost", 1.5f); });
            Mat("FxLine", "BayBay/Glow", m => m.SetFloat("_Mode", 2));
        }

        static void ImportModels(bool additionsOnly=false)
        {
            foreach (var path in Directory.GetFiles(Root + "Models", "*.fbx").Select(p => p.Replace('\\', '/')))
            {
                if (additionsOnly && !isNew(path)) continue;
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None; imp.importCameras = imp.importLights = false;
                foreach (var name in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().Select(m => m.name).ToArray())
                    imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), mats[name == "Team" ? "Team_Blue" : name.Split('.')[0]]);
                imp.SaveAndReimport();
            }
            foreach (var path in Directory.GetFiles(Root + "Icons", "*.png").Select(p => p.Replace('\\', '/')))
            {
                if (additionsOnly && !isNew(path)) continue;
                var t = (TextureImporter)AssetImporter.GetAtPath(path);
                t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.mipmapEnabled = true; t.maxTextureSize = 256; t.SaveAndReimport();
            }
        }

        static bool isNew(string path) => Path.GetFileNameWithoutExtension(path).Replace("Plane_", "") is "Kite" or "Anvil" or "Mirage";

        static PlaneData[] NewAircraft()
        {
            SkillData S(SkillId id,string t,float cd,string d) => new() { id=id,title=t,cooldown=cd,description=d };
            return new[] {
                Plane("Kite","Kite","IX-12 • Đánh chặn","Trượt ngang, giữ tâm ngắm rồi ép đối thủ vào điểm giao của bốn lưỡi cánh.",
                    830,49,116,33,.13f,280,215,true,0,0,
                    S(SkillId.SideSlip,"Đảo Cánh",6,"Trượt 24 m theo A/D. Bấm Q lần nữa trong 2 giây để đảo chiều."),
                    S(SkillId.BladeNet,"Lưới Săn",12,"4 lưỡi hội tụ ở 90 m, mỗi lưỡi 65 sát thương. Trúng 3 giảm 35% bẻ lái 2 giây."),.64f),
                Plane("Anvil","Anvil","HF-13 • Pháo đài cộng hưởng","Hút đối thủ về tâm rồi đánh bật bằng hai sóng xung kích.",
                    1280,40,76,68,.5f,215,255,false,0,0,
                    S(SkillId.TwinWave,"Song Chấn",8,"Hai sóng dài 120 m, mỗi sóng 105 sát thương. Trúng cả hai bị đẩy 15 m."),
                    S(SkillId.Gravity,"Trọng Trường",16,"Cảnh báo 0,8 giây rồi hút trong 32 m suốt 1,5 giây. Nổ gây 200. Boost để thoát."),.5f),
                Plane("Mirage","Mirage","SP-14 • Hỗ trợ đánh lạc hướng","Tạo mồi nhử và dẫn đội hình xuyên qua các cổng tăng tốc.",
                    960,45,106,28,.14f,250,220,true,0,0,
                    S(SkillId.Echo,"Phân Thân",10,"Hai bản sao hút khóa và tên lửa trong 4 giây. Tan khi trúng đạn."),
                    S(SkillId.Corridor,"Hành Lang Ánh Sáng",15,"3 cổng trong 6 giây. Qua cổng tăng 30% tốc độ, miễn làm chậm 2,5 giây."),.59f)
            };
        }

        // Import only this batch. Keep authored prefabs, scene edits and existing network slot order.
        [MenuItem("BayBay/Import flight 12-14")]
        public static void ImportFlight14()
        {
            AssetDatabase.Refresh();
            Materials(); ImportModels(true);
            var cfg=AssetDatabase.LoadAssetAtPath<GameConfig>(Root+"Data/GameConfig.asset");
            var batch=NewAircraft();
            cfg.planes=cfg.planes.Where(p=>!batch.Contains(p)).Concat(batch).ToArray();
            var bank=Resources.Load<SoundBank>("FlightBank");
            bank.clips=Resources.LoadAll<AudioClip>("Sound").OrderBy(x=>x.name).ToArray();
            EditorUtility.SetDirty(bank); EditorUtility.SetDirty(cfg); AssetDatabase.SaveAssets();
            foreach(var d in batch)
            {
                var tr=d.prefab.GetComponentsInChildren<Transform>();
                var muzzles=tr.Where(t=>t.name.StartsWith("Muzzle_")).ToArray();
                var engines=tr.Where(t=>t.name.StartsWith("Engine_Exhaust")).ToArray();
                Debug.Log($"BAYBAY {d.name} muzzle {muzzles[0].position} engine {engines[0].position} parts {tr.Length}");
                if(!d.icon || muzzles.Length!=2 || muzzles.Any(t=>t.position.z<=0) ||
                    engines.Any(t=>t.position.z>=0) || !tr.Any(t=>t.name.StartsWith("Wing_Trail")) ||
                    d.prefab.GetComponentsInChildren<MeshRenderer>().Any(r=>r.sharedMaterials.Any(m=>!m || m.shader.name!="BayBay/Toon")))
                    throw new System.Exception("Check aircraft axes or materials: "+d.name);
            }
            Debug.Log($"BAYBAY import {cfg.planes.Length} aircraft / {bank.clips.Length} audio");
        }

        static GameObject Model(string name, Transform parent)
        {
            // Ba máy bay của QuangHuy lấy lại từ bản web nên lưu dạng prefab thay vì FBX.
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Root + $"Models/{name}.prefab") ?? AssetDatabase.LoadAssetAtPath<GameObject>(Root + $"Models/{name}.fbx");
            var g = (GameObject)PrefabUtility.InstantiatePrefab(src);
            g.name = "Model"; g.transform.SetParent(parent, false);
            return g;
        }

        static GameObject SavePrefab(GameObject g)
        {
            var p = PrefabUtility.SaveAsPrefabAsset(g, Root + $"Prefabs/{g.name}.prefab"); Object.DestroyImmediate(g);
            return p;
        }

        static GameConfig Data()
        {
            SkillData S(SkillId id, string t, float cd, string d) => new() { id = id, title = t, cooldown = cd, description = d };
            // id, tên, vai trò, mô tả, máu, tốc độ, quay, sát thương, nhịp bắn, tốc độ đạn, tầm, nòng luân phiên, cụp cánh, nghiêng quạt
            var planes = new[]
            {
                Plane("XichUng", "Xích Ưng", "Đánh chặn", "Lao vào thật nhanh, dồn sát thương rồi thoát ra. Cụp cánh khi tăng tốc.",
                    880, 50, 100, 34, .13f, 260, 230, true, 28, 0,
                    S(SkillId.Dash, "Lộn lướt", 5, "Lộn vòng lao tới, né đạn trong chốc lát và gỡ làm chậm. Giữ A/D để lướt ngang."), S(SkillId.Missiles, "Tên lửa", 9, "Phóng 3 tên lửa bám theo mục tiêu đang khóa.")),
                Plane("SaoBang", "Sao Băng", "Tiêm kích đa dụng", "Cánh ngược, một động cơ khổng lồ. Cân bằng, dễ làm quen.",
                    950, 47, 104, 62, .24f, 250, 240, true, 34, 0,
                    S(SkillId.Barrage, "Mưa rốc-két", 10, "Bắn liên tiếp 10 quả rốc-két về phía tâm ngắm."), S(SkillId.Dash, "Lộn lướt", 6, "Lộn vòng lao tới, né đạn trong chốc lát và gỡ làm chậm.")),
                Plane("ThietGiap", "Thiết Giáp", "Pháo đài bay", "Trâu và chậm. Đi đầu đỡ đạn, dội bom mở đường.",
                    1350, 38, 74, 40, .15f, 220, 205, true, 8, 0,
                    S(SkillId.Shield, "Khiên", 11, "Giảm 75% sát thương nhận vào trong 3,5 giây."), S(SkillId.BombRun, "Rải bom", 9, "Chuỗi 6 vụ nổ nối nhau theo hướng ngắm, xuyên qua vách đá.")),
                Plane("UngNhan", "Ưng Nhãn", "Bắn tỉa tầm xa", "Pháo ray chạy dọc thân. Rất đau từ xa nhưng mỏng máu.",
                    760, 44, 88, 150, .8f, 420, 340, false, 14, 0,
                    S(SkillId.RailShot, "Pháo ray", 9, "Tia xuyên mọi địch trên đường thẳng, 330 sát thương."), S(SkillId.Cloak, "Tàng hình", 12, "Ẩn mình 5 giây, bay nhanh hơn. Bắn sẽ lộ diện.")),
                Plane("OngTho", "Ong Thợ", "Hỗ trợ", "Hai quạt ống. Hồi máu cho cả đội và khống chế địch ở gần.",
                    1050, 43, 108, 30, .13f, 230, 210, true, 0, 50,
                    S(SkillId.HealPulse, "Hồi máu", 10, "Hồi 28% máu cho mình và đồng đội ở gần."), S(SkillId.Emp, "Xung EMP", 10, "Gây sát thương quanh mình và làm chậm địch 50% trong 2,5 giây.")),
                Plane("BoNgua", "Bọ Ngựa", "Sát thủ cận chiến", "Hai càng dài, quay đầu gắt nhất đội. Áp sát rồi giật điện.",
                    900, 48, 118, 42, .28f, 240, 190, false, 30, 0,
                    S(SkillId.Dash, "Lộn lướt", 4.5f, "Lộn vòng lao tới, né đạn trong chốc lát và gỡ làm chậm."), S(SkillId.Emp, "Xung EMP", 11, "Gây sát thương quanh mình và làm chậm địch 50% trong 2,5 giây.")),
                Plane("CuDem", "Cú Đêm", "Phục kích", "Cánh liền thân tàng hình. Rải thủy lôi chặn đường đuổi.",
                    820, 46, 96, 66, .25f, 260, 235, true, 16, 0,
                    S(SkillId.Cloak, "Tàng hình", 11, "Ẩn mình 5 giây, bay nhanh hơn. Bắn sẽ lộ diện."), S(SkillId.Mines, "Thủy lôi", 9, "Thả 4 quả thủy lôi sau đuôi, nổ khi địch tới gần.")),
                Plane("CaMap", "Cá Mập", "Săn mồi", "Thân dày, hai giàn tên lửa. Bám mục tiêu không buông.",
                    1120, 43, 86, 36, .15f, 240, 220, true, 20, 0,
                    S(SkillId.Missiles, "Tên lửa", 8, "Phóng 3 tên lửa bám theo mục tiêu đang khóa."), S(SkillId.Shield, "Khiên", 13, "Giảm 75% sát thương nhận vào trong 3,5 giây.")),
                Plane("PhantomX", "Phantom X", "ST-03 • Phục kích", "Đột nhập sau đội hình, phá tàng hình và truy đuổi mục tiêu bị chậm.",
                    810, 51, 107, 32, .26f, 275, 220, false, 0, 0,
                    S(SkillId.PhaseShift, "Ẩn pha", 9, "Gỡ chậm, lướt rồi ẩn 3 giây. Bắn sẽ lộ diện."), S(SkillId.Disrupt, "Phá sóng", 10, "Quét nón 110 m, phá ẩn, gây 150 sát thương và làm chậm 2 giây."), .65f),
                Plane("Seraph", "Seraph", "SP-06 • Hộ vệ", "Bay sát đội hình, điều drone cứu nguy và che chắn cho cả nhóm.",
                    980, 44, 99, 46, .22f, 245, 210, true, 0, 0,
                    S(SkillId.RepairLink, "Tiếp sức", 10, "Drone hồi 3 đợt, mỗi đợt 10% máu cho đồng đội yếu nhất trong 100 m."), S(SkillId.Sanctuary, "Thánh vực", 15, "Gỡ chậm và giảm 75% sát thương trong 2 giây cho cả đội gần bạn (75 m)."), .56f),
                Plane("Inferno", "Inferno", "BM-05 • Ném bom", "Máy bay hạng nặng. Bung cánh và mở toàn bộ khoang để ép địch rời vị trí.",
                    1230, 39, 78, 49, .4f, 230, 230, false, 0, 0,
                    S(SkillId.Volley, "Hỏa tiễn", 9, "Mở hai giàn, phóng 6 rốc-két theo cặp, nổ lan trong 9 m."), S(SkillId.Apocalypse, "Tận thế", 16, "Cảnh báo rồi dội 3 đợt nổ dọc hướng ngắm, mỗi đợt 180 sát thương."), .44f),
            };
            var missile = new GameObject("Missile"); Model("Missile", missile.transform); var missilePrefab = SavePrefab(missile);
            var cfg = Asset(Root + "Data/GameConfig.asset", ScriptableObject.CreateInstance<GameConfig>, out _);
            cfg.font = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/BeVietnamPro-Medium.ttf"); cfg.fontBold = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/BeVietnamPro-Bold.ttf");
            cfg.planes = planes.Concat(NewAircraft()).ToArray(); cfg.missileModel = missilePrefab;
            cfg.teamBlue = mats["Team_Blue"]; cfg.teamRed = mats["Team_Red"]; cfg.glowBlue = mats["Glow_Blue"]; cfg.glowRed = mats["Glow_Red"];
            cfg.fxGlow = mats["FxGlow"]; cfg.fxSmoke = mats["FxSmoke"]; cfg.fxRing = mats["FxRing"]; cfg.fxLine = mats["FxLine"];
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        static PlaneData Plane(string id, string title, string role, string desc, float hp, float speed, float turn, float dmg, float interval, float bs, float range, bool alt, float fold, float tilt, SkillData s1, SkillData s2, float scale = .7f)
        {
            var d = Asset(Root + $"Data/{id}.asset", ScriptableObject.CreateInstance<PlaneData>, out bool created);
            if (created)
            {
                d.title = title; d.role = role; d.description = desc; d.maxHp = hp; d.speed = speed; d.turn = turn; d.damage = dmg; d.fireInterval = interval;
                d.bulletSpeed = bs; d.range = range; d.alternateMuzzles = alt; d.wingFold = fold; d.wingTilt = tilt; d.skill1 = s1; d.skill2 = s2;
            }
            d.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Root + $"Icons/{id}.png");
            var g = new GameObject("Plane_" + id) { layer = Damageable.PlaneLayer };
            var vis = new GameObject("Visual").transform; vis.SetParent(g.transform, false); Model("Plane_" + id, vis).transform.localScale = Vector3.one * scale;
            var rb = g.AddComponent<Rigidbody>(); rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            var c = g.AddComponent<SphereCollider>(); c.radius = 2.7f;
            c.sharedMaterial = Asset(Root + "Settings/Slippery.asset", () => new PhysicsMaterial { dynamicFriction = 0, staticFriction = 0, frictionCombine = PhysicsMaterialCombine.Minimum }, out _);
            var pc = g.AddComponent<PlaneController>(); pc.data = d; pc.visual = vis; pc.radius = 2.7f;
            d.prefab = SavePrefab(g); EditorUtility.SetDirty(d);
            return d;
        }

        // ---------------- Scene ----------------
        static void BuildScene(GameConfig cfg)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject Prefab(string name, string model, System.Action<GameObject> setup)
            {
                var g = new GameObject(name); if (model != null) Model(model, g.transform);
                setup(g); return SavePrefab(g);
            }
            void Solid(GameObject g, float r, float h, float y) { g.layer = Damageable.ObstacleLayer; var c = g.AddComponent<CapsuleCollider>(); c.radius = r; c.height = h; c.center = Vector3.up * y; }
            var rocks = Enumerable.Range(0, 4).Select(i => Prefab("Rock_" + i, "Rock_" + i, g => Solid(g, 9.8f, 190, 34))).ToArray();
            var crate = Prefab("Crate", "Crate", g =>
            {
                g.transform.GetChild(0).localScale = Vector3.one * 3.6f; g.AddComponent<BoxCollider>().size = Vector3.one * 7;
                var c = g.AddComponent<Crate>(); c.maxHp = 260; c.radius = 4.5f;
            });
            var cloud = Prefab("Cloud", "Cloud", g => { g.AddComponent<CloudZone>(); g.transform.GetChild(0).localScale = Vector3.one * 11; });
            var kit = Prefab("RepairKit", "RepairKit", g => { var k = g.AddComponent<RepairKit>(); k.visual = g.transform.GetChild(0); k.visual.localScale = Vector3.one * 6; });
            var basePf = Prefab("BaseCore", "BaseCore", g =>
            {
                g.layer = Damageable.ObstacleLayer; g.AddComponent<SphereCollider>().radius = 17; var b = g.AddComponent<BaseCore>(); b.radius = 17;
                b.crystal = g.GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("RotorY"));
            });
            GameObject Put(GameObject pf, Transform parent, Vector3 pos, float yaw = 0)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent); g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); return g;
            }

            if (Map.Length * 2 != ArenaGrid.H || Map.Any(row => row.Length * 2 != ArenaGrid.W))
                throw new System.InvalidOperationException("Kích thước Map phải bằng một phần tư lưới ArenaGrid.");

            var rnd = new System.Random(5); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var map = new GameObject("Map").transform;
            void Rock(float x, float z, float h) { var g = Put(rocks[rnd.Next(4)], map, new Vector3(x + R(-1.5f, 1.5f), 0, z + R(-1.5f, 1.5f)), R(0, 360)); g.transform.localScale = new Vector3(1.12f, h, 1.12f); }
            for (int r = 0; r < ArenaGrid.H; r++) for (int c = 0; c < ArenaGrid.W; c++)
            {
                char ch = Map[System.Math.Min(r, ArenaGrid.H - 1 - r)][System.Math.Min(c, ArenaGrid.W - 1 - c)];
                float x = (c + .5f) * ArenaGrid.Cell - ArenaGrid.HalfX, z = ArenaGrid.HalfZ - (r + .5f) * ArenaGrid.Cell;
                if (ch == '#') Rock(x, z, R(.92f, 1.2f));
                else if (ch == 'C') Put(crate, map, new Vector3(x, R(24, 44), z));
                else if (ch == '~') Put(cloud, map, new Vector3(x, R(24, 46), z), R(0, 360));
            }
            foreach (var z in new[] { -104, 0, 104 }) Put(kit, map, new Vector3(0, ArenaGrid.MidY, z));

            // Vách bao quanh; hai đầu hẻm chừa khoảng trống nhìn ra chân trời, có tường vô hình
            float hx = ArenaGrid.HalfX, hz = ArenaGrid.HalfZ;
            for (float x = -hx - 8; x <= hx + 8; x += 15) foreach (int sd in new[] { -1, 1 })
            {
                Rock(x, sd * (hz + 7), R(1, 1.35f)); if (rnd.Next(3) > 0) Rock(x + 6, sd * (hz + 25), R(1.3f, 1.7f));
            }
            for (float z = 62; z <= hz; z += 15) foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
            {
                Rock(sx * (hx + 7), sz * z, R(.8f, 1.25f)); Rock(sx * (hx + 26), sz * (z + 6), R(1, 1.5f));
            }
            // Dãy núi xa hai bên cửa hẻm
            foreach (var (x, z, k) in new[] { (110f, 95f, 1.5f), (150f, -110f, 1.8f), (240f, 150f, 2.2f), (280f, -170f, 2.4f), (200f, 60f, .9f), (320f, 75f, 1.3f), (380f, -70f, 1.2f) }) foreach (int sx in new[] { -1, 1 })
            {
                var g = Model("Rock_" + rnd.Next(4), map); g.name = "FarRock"; g.transform.SetPositionAndRotation(new Vector3((hx + x) * sx, -12, z), Quaternion.Euler(0, R(0, 360), 0)); g.transform.localScale = new Vector3(3 * k, .75f * k, 3 * k);
            }
            // Vòm đá bắc ngang hẻm, cao hơn trần bay
            foreach (var (x, z, yaw, k) in new[] { (-96f, 8f, 90f, 1.25f), (112f, -10f, 78f, 1.3f), (0f, 118f, 90f, 1.2f), (24f, -112f, 100f, 1.2f), (216f, 6f, 92f, 1.5f), (-212f, -4f, 88f, 1.5f), (354f, 12f, 82f, 1.25f), (-354f, -12f, 98f, 1.25f) })
            {
                var g = Model("Arch", map); g.name = "Arch"; g.transform.SetPositionAndRotation(new Vector3(x, 78, z), Quaternion.Euler(0, yaw, 0)); g.transform.localScale = Vector3.one * k;
            }
            var bounds = new GameObject("Bounds").transform;
            foreach (var (p, sz) in new[] { (new Vector3(0, 34, hz + 10), new Vector3(hx * 2 + 80, 200, 20)), (new Vector3(0, 34, -hz - 10), new Vector3(hx * 2 + 80, 200, 20)), (new Vector3(hx + 10, 34, 0), new Vector3(20, 200, hz * 2 + 80)), (new Vector3(-hx - 10, 34, 0), new Vector3(20, 200, hz * 2 + 80)) })
            {
                var w = new GameObject("Wall") { layer = Damageable.ObstacleLayer }; w.transform.SetParent(bounds); w.transform.position = p; w.AddComponent<BoxCollider>().size = sz;
            }

            // Trời, hậu kỳ, camera. Ánh sáng và sương nằm trong shader (Canyon.hlsl).
            RenderSettings.skybox = mats["Sky"]; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.gray; RenderSettings.fog = false;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            var profile = Asset(Root + "Settings/PostFx.asset", ScriptableObject.CreateInstance<VolumeProfile>, out bool newProfile);
            if (newProfile)
            {
                T Add<T>() where T : VolumeComponent { var v = profile.Add<T>(true); AssetDatabase.AddObjectToAsset(v, profile); return v; }
                var b = Add<Bloom>(); b.threshold.value = 1.0f; b.intensity.value = .8f; b.scatter.value = .6f; b.highQualityFiltering.value = false; b.dirtIntensity.value = 0;
                Add<Tonemapping>().mode.value = TonemappingMode.Neutral;
                var ca = Add<ColorAdjustments>(); ca.postExposure.value = .1f; ca.contrast.value = 10; ca.saturation.value = 14;
                var v2 = Add<Vignette>(); v2.intensity.value = .2f; v2.smoothness.value = .5f;
                EditorUtility.SetDirty(profile);
            }
            var vol = new GameObject("PostFx").AddComponent<Volume>(); vol.sharedProfile = profile;
            var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>(); cam.gameObject.AddComponent<AudioListener>(); cam.gameObject.AddComponent<CameraRig>();
            cam.fieldOfView = 62; cam.nearClipPlane = .5f; cam.farClipPlane = 1400; cam.clearFlags = CameraClearFlags.Skybox;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            cam.transform.SetPositionAndRotation(new Vector3(-ArenaGrid.SpawnX - 18, 40, 0), Quaternion.Euler(0, 90, 0));

            // Trận đấu
            var mm = new GameObject("MatchManager").AddComponent<MatchManager>(); mm.config = cfg;
            mm.blueBase = Put(basePf, null, new Vector3(-ArenaGrid.BaseX, 32, 0)).GetComponent<BaseCore>(); mm.blueBase.name = "Base_Blue"; mm.blueBase.team = Team.Blue;
            mm.redBase = Put(basePf, null, new Vector3(ArenaGrid.BaseX, 32, 0)).GetComponent<BaseCore>(); mm.redBase.name = "Base_Red"; mm.redBase.team = Team.Red;
            Transform[] Spawns(float x, string n) => new[] { 0, 30, -30 }.Select(z => { var t = new GameObject(n).transform; t.SetParent(mm.transform); t.position = new Vector3(x, ArenaGrid.MidY, z); return t; }).ToArray();
            mm.blueSpawns = Spawns(-ArenaGrid.SpawnX, "Spawn_Blue"); mm.redSpawns = Spawns(ArenaGrid.SpawnX, "Spawn_Red");
            new GameObject("HUD", typeof(RectTransform)).AddComponent<HUD>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // ---------------- Build ----------------
        [MenuItem("BayBay/Build Windows")]
        public static void BuildWindows() => Build("Builds/Windows/BayBay.exe", BuildOptions.None);
        public static void BuildStaged() => Build("Builds/Windows-Staged/BayBay.exe", BuildOptions.None);
        public static void BuildRoles() => Build("Builds/Windows-Roles/BayBay.exe", BuildOptions.None);
        public static void BuildTest() => Build("Builds/Test/BayBay.exe", BuildOptions.Development);

        [MenuItem("BayBay/Build Web")]
        public static void BuildWeb()
        {
            PlayerSettings.WebGL.template = "PROJECT:BayBay";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true; // chạy được trên mọi host tĩnh, không cần cấu hình header
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true; // tránh trình duyệt giữ bản cũ khi cập nhật
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            if (System.Environment.GetEnvironmentVariable("BAYBAY_LOCAL") != "1" && Directory.Exists("Builds/Web")) Directory.Delete("Builds/Web", true);
            // Khử răng cưa nhẹ hơn cho máy yếu; trả lại sau khi build
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Root + "Settings/URP_Asset.asset");
            int msaa = rp.msaaSampleCount;
            rp.msaaSampleCount = 2; EditorUtility.SetDirty(rp); AssetDatabase.SaveAssets();
            try { Build(System.Environment.GetEnvironmentVariable("BAYBAY_LOCAL") == "1" ? "Builds/WebLocal" : "Builds/Web", BuildOptions.None, BuildTarget.WebGL); }
            finally { rp.msaaSampleCount = msaa; EditorUtility.SetDirty(rp); AssetDatabase.SaveAssets(); }
        }

        static void Build(string path, BuildOptions opt, BuildTarget target = BuildTarget.StandaloneWindows64)
        {
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = path, target = target, options = opt,
                // BAYBAY_LOCAL=1: bản web kiểm thử, phòng nối thẳng trong máy
                extraScriptingDefines = System.Environment.GetEnvironmentVariable("BAYBAY_LOCAL") == "1" ? new[] { "BAYBAY_LOCAL" } : new string[0]
            });
            Debug.Log($"BAYBAY build {r.summary.result} errors={r.summary.totalErrors} {path}");
            if (r.summary.result == BuildResult.Succeeded)
            {
                bool web = target == BuildTarget.WebGL;
                string data = web ? path : Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + "_Data");
                if (BossImport.Bundles(Path.Combine(data, "StreamingAssets/Bosses"), target)) return;
                Debug.LogError("BAYBAY boss bundles failed");
            }
            if (Application.isBatchMode) EditorApplication.Exit(2);
        }
    }
}
