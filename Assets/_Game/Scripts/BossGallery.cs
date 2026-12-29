using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace BayBay
{
    /// Bộ sưu tập 14 tàu mẹ. Mỗi mô hình là một gói riêng trong StreamingAssets/Bosses, chỉ tải khi mở xem nên không làm game nặng thêm lúc khởi động.
    public static class BossCatalog
    {
        public sealed class Entry
        {
            public string id, title, trait, note, chapters; public float yaw = 40, pitch = 13;
        }
        static Entry E(string id, string title, string trait, string note, int n, float yaw, float pitch) =>
            new() { id = id, title = title, trait = trait, note = note, chapters = $"Chương {n * 5 - 4}–{n * 5}", yaw = yaw, pitch = pitch };
        // yaw, pitch: hướng nhìn gần với tranh gốc
        public static readonly Entry[] All =
        {
            E("Goliath", "GOLIATH", "Pháo đài bọc thép", "Hai mũi giáp kẹp lõi năng lượng, pháo tháp trên boong.", 1, 38, 14),
            E("Leviathan", "LEVIATHAN", "Cá voi cơ khí", "Vây bơi hai bên, hàng mang phát sáng dọc thân.", 2, 42, 13),
            E("Hydra", "HYDRA", "Ba đầu pháo độc lập", "Mỗi đầu gắn trên một cổ khớp và ngắm riêng.", 3, 46, 12),
            E("Tempest", "TEMPEST", "Điều khiển sấm sét", "Vành tàu khổng lồ mang ba tháp thu lôi.", 4, 33, 14),
            E("Aegis", "AEGIS", "Khiên năng lượng", "Sáu tấm khiên lục giác bao quanh thành trung tâm.", 5, 29, 15),
            E("HiveQueen", "HIVE QUEEN", "Điều khiển đàn drone", "Tổ ong ngược dưới bụng, bốn cánh giáp che chắn.", 6, -45, 10),
            E("Kraken", "KRAKEN", "Cánh tay cơ khí", "Tàu phá băng với tám cánh tay kẹp.", 7, 46, 11),
            E("Eclipse", "ECLIPSE", "Tàng hình và phân thân", "Hai lưỡi liềm ôm lấy lõi pha lê tím.", 8, 66, 13),
            E("Chronos", "CHRONOS", "Biến đổi tốc độ", "Ba vòng thời gian quay quanh thân tàu.", 9, 54, 18),
            E("Ragnarok", "RAGNAROK", "Hỏa lực diện rộng", "Thiết giáp hạm mũi húc, ba ống khói lò rực lửa.", 10, 58, 11),
            E("Archangel", "ARCHANGEL", "Hồi phục và năng lượng", "Thánh đường bay với sáu cánh và vầng hào quang.", 11, 28, 13),
            E("Abyss", "ABYSS", "Hố xoáy trọng lực", "Bốn mảng thân tàu quây quanh một hố đen.", 12, 74, 10),
            E("Oblivion", "OBLIVION", "Pháo hủy diệt", "Hai ray gia tốc song song chạy dọc thân tàu.", 13, 33, 23),
            E("Omega", "OMEGA", "Boss cuối", "Pháo đài sừng vàng mang viên tinh thể đỏ.", 14, 27, 11),
        };
        public static int Find(string id) => System.Array.FindIndex(All, e => string.Equals(e.id, id, System.StringComparison.OrdinalIgnoreCase));
    }

    /// Phòng trưng bày riêng, chụp vào RenderTexture và chỉ giữ một boss trong bộ nhớ.
    public sealed class BossStage : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler, IScrollHandler
    {
        static readonly Vector3 Origin = new(0, 6000, 0);
        public RenderTexture Output { get; private set; }
        public System.Action<string> onStatus;
        public System.Action<Vector3> onSize;
        Camera cam;
        GameObject model;
        AssetBundle bundle;
        UnityWebRequest request;
        Coroutine loading;
        float yaw, pitch, zoom = 1, zoomTo = 1, radius = 1, heldAt = -9;
        bool held;
        public bool Ready => model;

        void Awake()
        {
            Output = new RenderTexture(1480, 830, 24, RenderTextureFormat.ARGB32) { name = "BossGallery", antiAliasing = 4 };
            cam = new GameObject("BossGalleryCam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.16f, .27f, .42f, 0);
            cam.fieldOfView = 20; cam.nearClipPlane = 5; cam.farClipPlane = 3000; cam.allowHDR = false; cam.targetTexture = Output; cam.enabled = false;
        }

        void OnDisable() { Unload(); if (cam) cam.enabled = false; }
        void OnDestroy() { if (cam) Destroy(cam.gameObject); if (Output) { Output.Release(); Destroy(Output); } }

        void Unload()
        {
            if (loading != null) StopCoroutine(loading);
            loading = null;
            if (request != null) { request.Abort(); request.Dispose(); request = null; }
            if (model) Destroy(model);
            model = null;
            if (bundle) bundle.Unload(true);
            bundle = null;
        }

        public void Show(BossCatalog.Entry e)
        {
            Unload();
            yaw = e.yaw; pitch = e.pitch; zoom = zoomTo = 1; heldAt = Time.unscaledTime; held = false;
            cam.enabled = true;
            loading = StartCoroutine(Load(e));
        }

        IEnumerator Load(BossCatalog.Entry e)
        {
            onStatus?.Invoke("Đang tải mô hình...");
            GameObject source = null; Material skin = null;
#if UNITY_EDITOR
            source = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Models/Boss/{e.id}_LOD0.fbx");
            skin = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Game/Models/Boss/{e.id}_LOD0.mat");
            yield return null;
#else
            string file = Application.streamingAssetsPath + "/Bosses/" + e.id.ToLowerInvariant();
            // buildGUID đổi theo mỗi bản build, trình duyệt không dùng nhầm gói cũ
            string url = file.Contains("://") ? file + "?v=" + Application.buildGUID : new System.Uri(file).AbsoluteUri;
            request = UnityWebRequestAssetBundle.GetAssetBundle(url);
            var wait = request.SendWebRequest();
            while (!wait.isDone) { onStatus?.Invoke($"Đang tải mô hình...  {Mathf.RoundToInt(request.downloadProgress * 100)}%"); yield return null; }
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("Boss gallery: " + request.error);
                request.Dispose(); request = null; loading = null;
                onStatus?.Invoke("Không tải được mô hình. Bấm lại vào boss để thử lại.");
                yield break;
            }
            bundle = DownloadHandlerAssetBundle.GetContent(request);
            request.Dispose(); request = null;
            if (bundle)
            {
                var a = bundle.LoadAssetAsync<GameObject>("model"); yield return a; source = a.asset as GameObject;
                var b = bundle.LoadAssetAsync<Material>("skin"); yield return b; skin = b.asset as Material;
            }
#endif
            loading = null;
            if (!source || !skin) { onStatus?.Invoke("Không mở được mô hình này."); yield break; }
            model = Instantiate(source, Origin, Quaternion.identity);
            var clear = new MaterialPropertyBlock(); clear.SetFloat("_Fog", 0);   // phòng trưng bày không có sương hẻm núi
            var parts = model.GetComponentsInChildren<Renderer>();
            foreach (var r in parts) { r.sharedMaterial = skin; r.SetPropertyBlock(clear); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var box = parts[0].bounds;
            foreach (var r in parts) box.Encapsulate(r.bounds);
            model.transform.position += Origin - box.center;
            radius = box.extents.magnitude; model.name = e.id; model.AddComponent<BossMotion>();
            onSize?.Invoke(box.size); onStatus?.Invoke("");
            Aim();
        }

        void Update()
        {
            if (!model) return;
            if (!held && Time.unscaledTime - heldAt > 3) yaw += Time.unscaledDeltaTime * 9;
            zoom = Mathf.Lerp(zoom, zoomTo, 1 - Mathf.Exp(-10 * Time.unscaledDeltaTime));
            Aim();
        }

        void Aim()
        {
            // yaw 0 là nhìn thẳng vào mũi tàu (+Z)
            var dir = Quaternion.Euler(-pitch, -yaw, 0) * Vector3.forward;
            cam.transform.position = Origin + dir * radius * 4.1f * zoom;
            cam.transform.LookAt(Origin);
        }

        public void Zoom(float k) { zoomTo = Mathf.Clamp(zoomTo * k, .32f, 1.5f); heldAt = Time.unscaledTime; }
        public void OnPointerDown(PointerEventData e) => held = true;
        public void OnPointerUp(PointerEventData e) { held = false; heldAt = Time.unscaledTime; }
        public void OnDrag(PointerEventData e)
        {
            float k = 300f / Mathf.Max(1, Screen.height);
            yaw -= e.delta.x * k; pitch = Mathf.Clamp(pitch - e.delta.y * k, -85, 85);
        }
        public void OnScroll(PointerEventData e) => Zoom(e.scrollDelta.y > 0 ? .88f : 1.14f);
    }

    public partial class HUD
    {
        RectTransform bossScreen;
        BossStage bossStage;
        Text bossTitle, bossTrait, bossNote, bossChapter, bossSize, bossStatus, bossCount;
        readonly Image[] bossRims = new Image[14];
        int bossIndex;
        bool bossOpen;
        MenuStep bossReturn;
        static bool bossLinkUsed;

        void BuildBossGallery()
        {
            var thumbs = Resources.Load<Texture2D>("Bosses/Thumbs");
            bossScreen = Full("BossGallery", layout);
            var sky = Full("Backdrop", bossScreen);
            sky.offsetMin = Vector2.one * -4000; sky.offsetMax = Vector2.one * 4000;
            sky.gameObject.AddComponent<Image>().color = WInk;
            var bg = WBox(bossScreen, 0, 45, 1920, 830, Color.white);
            bg.sprite = MakeVertGradSprite(new Color(.33f, .47f, .62f), new Color(.07f, .13f, .25f)); bg.type = Image.Type.Simple;
            bg.rectTransform.offsetMin = new Vector2(-4000, bg.rectTransform.offsetMin.y); bg.rectTransform.offsetMax = new Vector2(4000, bg.rectTransform.offsetMax.y);

            var view = Rect("Stage", bossScreen, Mid, new Vector2(-220, 45), new Vector2(1480, 830)).gameObject.AddComponent<RawImage>();
            bossStage = view.gameObject.AddComponent<BossStage>();
            bossStage.onStatus = s => bossStatus.text = s;
            bossStage.onSize = v => bossSize.text = $"Dài {v.z:0} m • Rộng {v.x:0} m • Cao {v.y:0} m";
            view.texture = bossStage.Output;
            bossStatus = WText(bossScreen, -220, 45, 900, "", 28, Color.white);
            WText(bossScreen, -220, -340, 900, "Kéo để xoay   •   Lăn chuột để phóng to   •   Phím mũi tên để đổi boss", 21, WMuted);

            var bar = WBox(bossScreen, 0, 500, 1920, 80, WInk); Flat(bar);
            var back = WBox(bar.transform, -890, 0, 86, 49, WBlue); Wire(back, "Back", LeaveBosses); WArrow(back.transform, 0, 0, -1, Color.white, 21);
            WText(bar.transform, -500, 2, 620, "BỘ SƯU TẬP BOSS", 36, Color.white, true);
            bossCount = WText(bar.transform, 780, 0, 300, "", 26, WIce);

            var card = WBox(bossScreen, 725, 105, 430, 610, WInk).transform;
            bossChapter = WText(card, 0, 252, 374, "", 24, WIce, true);
            bossTitle = WText(card, 0, 192, 374, "", 50, Color.white, true);
            bossTrait = WText(card, 0, 128, 374, "", 28, Gold, true);
            WBox(card, 0, 92, 374, 2, WLine);
            bossNote = Txt(card, Mid, new Vector2(0, 5), new Vector2(374, 140), "", 25, WMuted, TextAnchor.UpperLeft);
            bossSize = WText(card, 0, -112, 390, "", 19, Color.white, true);
            for (int d = -1; d <= 1; d += 2)
            {
                int dir = d;
                var step = WBox(card, 94 * d, -178, 180, 62, WBlue); Wire(step, "Boss " + d, () => PickBoss(bossIndex + dir)); WArrow(step.transform, 0, 0, d, WIce, 24);
                var zoom = WBox(card, 94 * d, -252, 180, 62, WBlue); Wire(zoom, "Zoom " + d, () => bossStage.Zoom(dir > 0 ? .8f : 1.25f)); WText(zoom.transform, 0, 0, 170, d > 0 ? "Phóng to" : "Thu nhỏ", 23, Color.white);
            }

            for (int i = 0; i < bossRims.Length; i++)
            {
                int k = i;
                var rim = bossRims[i] = WBox(bossScreen, (i - 6.5f) * 135, -455, 129, 134, WLine);
                Wire(rim, "Boss " + BossCatalog.All[i].id, () => PickBoss(k));
                var face = WBox(rim.transform, 0, 0, 123, 128, WBlue).transform;
                BossThumb(face, thumbs, i, new Vector2(0, 20), new Vector2(121, 81));
                WText(face, 0, -44, 116, BossCatalog.All[i].title, 16, Color.white).resizeTextMaxSize = 32;
            }
            bossScreen.gameObject.SetActive(false);

            // Lối vào: thanh đầu trang chọn chế độ, đảo nổi và màn đăng nhập (xem không cần tài khoản)
            var tl = Vector2.up;
            var modesBtn = BtnSmall(modeScreen, tl, new Vector2(94, -112), new Vector2(262, 56), "Bộ sưu tập boss", Slate, OpenBosses, 22); modesBtn.name = "BossGalleryModes";
            var hubBtn = Img(lobbyHubScreen, tl, new Vector2(22, -382), new Vector2(106, 86), new Color(.055f, .095f, .205f, .82f)); hubBtn.name = "BossGalleryHub"; hubBtn.raycastTarget = true;
            hubBtn.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.PlayUI(Sfx.Click); OpenBosses(); });
            BossThumb(hubBtn.transform, thumbs, 13, new Vector2(0, 11), new Vector2(84, 56));
            NoShadow(Txt(hubBtn.transform, Bottom, new Vector2(0, 4), new Vector2(102, 24), "Bộ sưu tập boss", 13, Color.white, TextAnchor.MiddleCenter, true));
            BtnSmall(authScreen, tl, new Vector2(72, -146), new Vector2(262, 56), "Bộ sưu tập boss", Slate, OpenBosses, 22).name = "BossGalleryAuth";
        }

        void BossThumb(Transform parent, Texture2D atlas, int i, Vector2 pos, Vector2 size)
        {
            var pic = Rect("Thumb", parent, Mid, pos, size).gameObject.AddComponent<RawImage>();
            pic.texture = atlas; pic.raycastTarget = false; pic.uvRect = new UnityEngine.Rect(i % 4 / 4f, 1 - (i / 4 + 1) / 4f, .25f, .25f);
        }

        /// Link có đuôi ?boss hoặc ?boss=Kraken thì mở thẳng bộ sưu tập.
        void BossesFromLink()
        {
            if (bossLinkUsed) return;
            bossLinkUsed = true;
            var m = System.Text.RegularExpressions.Regex.Match(Application.absoluteURL ?? "", @"[?&]boss(?:=(\w+))?(?:[&#]|$)");
            if (!m.Success) return;
            bossIndex = Mathf.Max(0, BossCatalog.Find(m.Groups[1].Value));
            OpenBosses();
        }

        void OpenBosses()
        {
            if (NetGame.I.Busy || NetGame.I.Joined || step == MenuStep.Bosses) return;
            bossReturn = step;
            SetStep(MenuStep.Bosses);
            bossOpen = true;
            PickBoss(bossIndex);
        }

        void LeaveBosses() { bossOpen = false; SetStep(bossReturn); }

        void PickBoss(int i)
        {
            int n = BossCatalog.All.Length;
            bossIndex = (i % n + n) % n;
            var e = BossCatalog.All[bossIndex];
            bossTitle.text = e.title; bossTrait.text = e.trait; bossNote.text = e.note; bossChapter.text = e.chapters; bossSize.text = "";
            bossCount.text = $"{bossIndex + 1} / {n}";
            for (int k = 0; k < n; k++) bossRims[k].color = k == bossIndex ? WIce : WLine;
            bossStage.Show(e);
        }

        void TickBosses()
        {
            var keys = Keyboard.current;
            if (step != MenuStep.Bosses || keys == null) return;
            if (keys.leftArrowKey.wasPressedThisFrame) PickBoss(bossIndex - 1);
            else if (keys.rightArrowKey.wasPressedThisFrame) PickBoss(bossIndex + 1);
        }
    }
}
