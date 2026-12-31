using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BayBay
{
    /// Sân khấu 3D Hybrid cho Nhà Máy Chế Tạo:
    /// Bệ phóng 3D thật + vòng năng lượng xoay + hạt bụi/tia lửa + máy bay 3D thật giữ màu gốc.
    /// Chụp qua Camera phụ vào RenderTexture trong suốt (chỉ bật khi mở màn Nhà Máy).
    public sealed class FactoryStage3D : MonoBehaviour
    {
        public static readonly Vector3 StageOrigin = new(900, 140, 0);
        const float FactoryFov = 38f, WorkshopFov = 30f;
        const float FactoryDeckY = -1.65f, WorkshopDeckY = .55f;
        bool inWorkshop;
        Renderer lowerPlate, upperPlate;
        internal string DisplayedAircraft => currentAsset;
        internal bool IsLooping => looping;
        internal bool WorkshopActive => active && inWorkshop;
        const int TexW = 1280, TexH = 960;
        const float LoopDuration = 1.85f;
        const float TargetRadius = 5.8f;
        const float IdleYaw = 148f;
        const float IdlePitch = 8f;

        public RenderTexture OutputTexture { get; private set; }

        Camera stageCam;
        Transform stageRoot, pedestalRoot, jetPivot, jetModelHolder;
        Transform ringInner, ringMid, ringOuter, beamRoot, shockRing;
        Material matBase, matDeck, matRingIn, matRingMid, matRingOut, matBeam, matFlame, matTrail, matParticle, matShock;
        ParticleSystem motes, burstPs, exhaustSparkPs;
        readonly List<TrailRenderer> trails = new();
        readonly List<Transform> flames = new();
        readonly List<Transform> flameCores = new();
        readonly List<Transform> exhaustSockets = new();

        sealed class DisplayModel
        {
            public GameObject root;
            public SpecialistRig rig;
            public float scale;
            public TrailRenderer[] trails;
            public Transform[] flames, cores, sockets;
        }
        // Only cache aircraft actually shown. All belong to this stage.
        readonly Dictionary<string,DisplayModel> displayModels=new();
        GameObject currentModel;
        string currentAsset = "";
        string currentModelKey;
        bool isLimited, active, looping, apexSoundPlayed;
        float loopTime, yaw = IdleYaw, pitch = IdlePitch, yawVel, heldAt = -10f;
        float ringSpinMul = 1f, hoverScale = 1f, shockTimer = -1f, exhaustEmitAcc, idleSparkAcc;
        float modelScaleFactor = 1f;
        Color shockColor = new(.3f, .96f, .9f, 1f);
        Vector3 jetBaseLocal = new(0, 3.65f, 0);

        public static FactoryStage3D Create(Transform owner, GameConfig cfg)
        {
            var go = new GameObject("FactoryStage3D");
            go.transform.SetParent(owner, false);
            var st = go.AddComponent<FactoryStage3D>();
            st.Initialize(cfg);
            return st;
        }

        void Initialize(GameConfig cfg)
        {
            OutputTexture = new RenderTexture(TexW, TexH, 24, RenderTextureFormat.ARGB32)
            {
                name = "Factory3D_RT",
                antiAliasing = 4,
                filterMode = FilterMode.Bilinear
            };


            stageRoot = new GameObject("FactoryStage3D_World").transform;
            stageRoot.position = StageOrigin;

            // Camera phụ góc hero chếch nhẹ từ trên nhìn xuống bệ phóng
            var camGo = new GameObject("FactoryStageCam");
            camGo.transform.SetParent(stageRoot, false);
            camGo.transform.localPosition = new Vector3(0, 9.2f, -27.5f);
            camGo.transform.LookAt(StageOrigin + new Vector3(0, 2.5f, 0));
            stageCam = camGo.AddComponent<Camera>();
            stageCam.clearFlags = CameraClearFlags.SolidColor;
            stageCam.backgroundColor = new Color(0, 0, 0, 0);
            stageCam.fieldOfView = FactoryFov;
            stageCam.nearClipPlane = 0.5f;
            stageCam.farClipPlane = 90f;
            stageCam.targetTexture = OutputTexture;
            stageCam.allowHDR = false;
            stageCam.allowMSAA = true;

            // Vật liệu nhân bản từ shader sẵn có của project (chắc chắn không lỗi shader hồng)
            var toonSrc = cfg && cfg.teamBlue ? cfg.teamBlue : null;
            var ringSrc = cfg && cfg.fxRing ? cfg.fxRing : null;
            var glowSrc = cfg && cfg.fxGlow ? cfg.fxGlow : null;
            var lineSrc = cfg && cfg.fxLine ? cfg.fxLine : null;

            matBase = toonSrc ? new Material(toonSrc) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            matDeck = toonSrc ? new Material(toonSrc) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            SetToonProps(matBase, new Color(.14f, .24f, .32f), .8f, 65f, Color.black);
            SetToonProps(matDeck, new Color(.08f, .14f, .22f), .5f, 40f, Color.black);

            matRingIn = ringSrc ? new Material(ringSrc) : null;
            matRingMid = ringSrc ? new Material(ringSrc) : null;
            matRingOut = ringSrc ? new Material(ringSrc) : null;
            matBeam = glowSrc ? new Material(glowSrc) : null;
            matFlame = glowSrc ? new Material(glowSrc) : null;
            matTrail = lineSrc ? new Material(lineSrc) : null;
            matParticle = glowSrc ? new Material(glowSrc) : null;
            matShock = ringSrc ? new Material(ringSrc) : null;

            if (matRingIn) { matRingIn.SetFloat("_Mode", 1); matRingIn.SetFloat("_Dst", 1); matRingIn.SetFloat("_Boost", 2.2f); }
            if (matRingMid) { matRingMid.SetFloat("_Mode", 1); matRingMid.SetFloat("_Dst", 1); matRingMid.SetFloat("_Boost", 1.8f); }
            if (matRingOut) { matRingOut.SetFloat("_Mode", 1); matRingOut.SetFloat("_Dst", 1); matRingOut.SetFloat("_Boost", 2.4f); }
            if (matBeam) { matBeam.SetFloat("_Mode", 0); matBeam.SetFloat("_Dst", 1); matBeam.SetFloat("_Boost", 1.3f); }
            if (matFlame) { matFlame.SetFloat("_Mode", 0); matFlame.SetFloat("_Dst", 1); matFlame.SetFloat("_Boost", 2.6f); }
            if (matParticle) { matParticle.SetFloat("_Mode", 0); matParticle.SetFloat("_Dst", 1); matParticle.SetFloat("_Boost", 2.0f); }
            if (matShock) { matShock.SetFloat("_Mode", 1); matShock.SetFloat("_Dst", 1); matShock.SetFloat("_Boost", 3.0f); SetGlow(matShock, Color.clear); }

            BuildPedestal();
            BuildMotes();

            jetPivot = new GameObject("JetPivot").transform;
            jetPivot.SetParent(stageRoot, false);
            jetPivot.localPosition = jetBaseLocal;
            jetModelHolder = new GameObject("JetModelHolder").transform;
            jetModelHolder.SetParent(jetPivot, false);

            ApplyThemeColors();
            SetActive(false);
        }

        static void SetToonProps(Material m, Color col, float spec, float gloss, Color emis)
        {
            if (!m) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_Spec")) m.SetFloat("_Spec", spec);
            if (m.HasProperty("_Gloss")) m.SetFloat("_Gloss", gloss);
            if (m.HasProperty("_Emission")) m.SetColor("_Emission", emis);
            if (m.HasProperty("_Fog")) m.SetFloat("_Fog", 0f);
        }

        void BuildPedestal()
        {
            pedestalRoot = new GameObject("Pedestal3D").transform;
            pedestalRoot.SetParent(stageRoot, false);
            pedestalRoot.localPosition = Vector3.up * FactoryDeckY;

            // Bệ kim loại bậc dưới
            var lower = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lower.name = "BaseLower";
            Destroy(lower.GetComponent<Collider>());
            lower.transform.SetParent(pedestalRoot, false);
            lower.transform.localPosition = new Vector3(0, -0.35f, 0);
            lower.transform.localScale = new Vector3(13.8f, 0.34f, 13.8f);
            lowerPlate = lower.GetComponent<Renderer>();
            lowerPlate.sharedMaterial = matBase;

            // Đĩa phóng trung tâm
            var upper = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            upper.name = "BaseUpper";
            Destroy(upper.GetComponent<Collider>());
            upper.transform.SetParent(pedestalRoot, false);
            upper.transform.localPosition = new Vector3(0, -0.02f, 0);
            upper.transform.localScale = new Vector3(10.6f, 0.22f, 10.6f);
            upperPlate = upper.GetComponent<Renderer>();
            upperPlate.sharedMaterial = matDeck;

            // 3 vòng năng lượng đồng tâm + 1 vòng sóng xung kích bung ra khi cất/hạ cánh hoặc đổi tab
            ringInner = MakeFlatRing("RingInner", pedestalRoot, 0.23f, 8.6f, matRingIn);
            ringMid = MakeFlatRing("RingMid", pedestalRoot, 0.48f, 12.2f, matRingMid);
            ringOuter = MakeFlatRing("RingOuter", pedestalRoot, 1.05f, 15.6f, matRingOut);
            shockRing = MakeFlatRing("ShockRing", pedestalRoot, 0.65f, 6f, matShock);
            shockRing.gameObject.SetActive(false);

            // Cột ánh sáng mềm tỏa nhẹ từ tâm bệ phóng lên bụng máy bay
            beamRoot = new GameObject("EnergyBeam").transform;
            beamRoot.SetParent(pedestalRoot, false);
            beamRoot.localPosition = new Vector3(0, 4.2f, 0);
            if (matBeam)
            {
                for (int i = 0; i < 2; i++)
                {
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Destroy(q.GetComponent<Collider>());
                    q.transform.SetParent(beamRoot, false);
                    q.transform.localRotation = Quaternion.Euler(0, i * 90f, 0);
                    q.transform.localScale = new Vector3(12f, 9f, 1f);
                    q.GetComponent<Renderer>().sharedMaterial = matBeam;
                }
            }
        }

        static Transform MakeFlatRing(string n, Transform parent, float y, float size, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = n;
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localPosition = new Vector3(0, y, 0);
            q.transform.localRotation = Quaternion.Euler(90, 0, 0);
            q.transform.localScale = Vector3.one * size;
            if (mat) q.GetComponent<Renderer>().sharedMaterial = mat;
            return q.transform;
        }

        void BuildMotes()
        {
            var go = new GameObject("FactoryMotes");
            go.transform.SetParent(stageRoot, false);
            go.transform.localPosition = new Vector3(0, -1.2f, 0);
            motes = go.AddComponent<ParticleSystem>();

            var main = motes.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 90;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.58f);

            var em = motes.emission;
            em.rateOverTime = 24f;

            var sh = motes.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 6.8f;
            sh.rotation = new Vector3(-90, 0, 0);

            var col = motes.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .25f), new GradientAlphaKey(0, 1) }
            );
            col.color = g;

            var sz = motes.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0.5f, 1, 0f));

            var pr = go.GetComponent<ParticleSystemRenderer>();
            if (matParticle) pr.sharedMaterial = matParticle;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Hệ hạt nổ tia lửa / phản lực dùng Emit() theo sự kiện (cất cánh, đáp, đổi tab, triệu hồi)
            var bgo = new GameObject("FactoryBurstVFX");
            bgo.transform.SetParent(stageRoot, false);
            burstPs = bgo.AddComponent<ParticleSystem>();
            burstPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var bm = burstPs.main;
            bm.playOnAwake = false;
            bm.loop = false;
            bm.simulationSpace = ParticleSystemSimulationSpace.World;
            bm.maxParticles = 320;
            var bem = burstPs.emission; bem.enabled = false;
            var bsz = burstPs.sizeOverLifetime;
            bsz.enabled = true;
            bsz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1f, 1, 0f));
            var bcol = burstPs.colorOverLifetime;
            bcol.enabled = true;
            var bg = new Gradient();
            bg.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.85f, .35f), new GradientAlphaKey(0, 1) }
            );
            bcol.color = bg;
            var bpr = bgo.GetComponent<ParticleSystemRenderer>();
            if (matParticle) bpr.sharedMaterial = matParticle;
            bpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Hệ hạt tia lửa bô kéo vệt dài (Stretched) bắn thẳng về phía sau động cơ
            var sgo = new GameObject("FactoryExhaustSparks");
            sgo.transform.SetParent(stageRoot, false);
            exhaustSparkPs = sgo.AddComponent<ParticleSystem>();
            exhaustSparkPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sm = exhaustSparkPs.main;
            sm.playOnAwake = false;
            sm.loop = false;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.maxParticles = 420;
            sm.gravityModifier = 0.08f;
            var sem = exhaustSparkPs.emission; sem.enabled = false;
            var ssz = exhaustSparkPs.sizeOverLifetime;
            ssz.enabled = true;
            ssz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1.0f, 1, 0.0f));
            var scol = exhaustSparkPs.colorOverLifetime;
            scol.enabled = true;
            var sg = new Gradient();
            sg.SetKeys(
                new[] { new GradientColorKey(new Color(1f, .98f, .90f), 0), new GradientColorKey(Color.white, .35f), new GradientColorKey(new Color(1f, .42f, .08f), 1) },
                new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(.9f, .35f), new GradientAlphaKey(0f, 1) }
            );
            scol.color = sg;
            var spr = sgo.GetComponent<ParticleSystemRenderer>();
            if (matParticle) spr.sharedMaterial = matParticle;
            spr.renderMode = ParticleSystemRenderMode.Stretch;
            spr.velocityScale = 0.14f;
            spr.lengthScale = 2.6f;
            spr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void TriggerShockwave(Color col, int sparkCount = 28)
        {
            if (!active) return;
            shockColor = col;
            shockTimer = 0f;
            if (shockRing) shockRing.gameObject.SetActive(true);
            ringSpinMul = Mathf.Max(ringSpinMul, 3.6f);
            if (!burstPs) return;
            Vector3 center = pedestalRoot.TransformPoint(Vector3.up * .55f);
            for (int i = 0; i < sparkCount; i++)
            {
                float ang = (i / (float)sparkCount) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                float spd = Random.Range(4.5f, 13.5f);
                var vel = new Vector3(Mathf.Cos(ang) * spd, Random.Range(2.4f, 8.8f), Mathf.Sin(ang) * spd);
                burstPs.Emit(new ParticleSystem.EmitParams
                {
                    position = center + new Vector3(Mathf.Cos(ang) * 2.2f, 0, Mathf.Sin(ang) * 2.2f),
                    velocity = vel,
                    startColor = col,
                    startSize = Random.Range(0.28f, 0.72f),
                    startLifetime = Random.Range(0.42f, 0.85f)
                }, 1);
            }
        }

        // Reuse the hangar camera and the ship's exhaust sockets for the reveal.
        Transform gate;
        LineRenderer crest;
        Material gateMat;
        bool revealing, launching;
        AircraftFX revealFX;
        Color revealTint;
        Vector3 parkedCamera;
        Quaternion parkedRotation;
        float parkedFov;

        internal void PrepareGate()
        {
            if(gate) return;
            CreateGate();
            gate.gameObject.SetActive(false);
            crest.enabled=false;
        }

        void CreateGate()
        {
            gateMat = new Material(matRingIn);
            var disk = GameObject.CreatePrimitive(PrimitiveType.Quad);
            disk.name = "Launch aperture";
            Destroy(disk.GetComponent<Collider>());
            gate = disk.transform;
            gate.SetParent(stageRoot, false);
            disk.GetComponent<Renderer>().sharedMaterial = gateMat;
            crest = new GameObject("Airframe signature").AddComponent<LineRenderer>();
            crest.transform.SetParent(stageRoot, false);
            crest.sharedMaterial = matTrail;
            crest.useWorldSpace = false;
            crest.alignment = LineAlignment.TransformZ;
            crest.loop = true;
            crest.widthMultiplier = .085f;
        }

        internal void BeginReveal(PlaneData plane, bool limited, Color tint)
        {
            if (!revealing)
            {
                parkedCamera = stageCam.transform.localPosition;
                parkedRotation = stageCam.transform.localRotation;
                parkedFov = stageCam.fieldOfView;
                if (!gate) CreateGate();
            }
            revealing = true;
            shockTimer = -1;
            shockRing.gameObject.SetActive(false);
            launching = false;
            revealTint = tint;
            revealFX = plane ? AircraftFX.Find(plane.name) : null;
            if (plane) ShowPlane(plane, limited);
            ResetPose();
            burstPs.Clear();
            exhaustSparkPs.Clear();
            jetPivot.gameObject.SetActive(false);
            gate.gameObject.SetActive(true);
            gate.localPosition = new Vector3(0, 5, 6);
            crest.enabled = revealFX != null;
            if (revealFX != null)
            {
                crest.positionCount = revealFX.Outline.Length;
                crest.SetPositions(revealFX.Outline);
                crest.transform.localPosition = new Vector3(0, 5, 5.8f);
            }
            Color core = revealFX?.Core ?? tint;
            SetGlow(matRingIn, core);
            SetGlow(matRingMid, tint);
            SetGlow(matFlame, core);
            SetGlow(matParticle, Color.white);
            foreach (var trail in trails)
            {
                trail.startColor = core;
                Color edge = revealFX?.Edge ?? tint;
                edge.a = 0;
                trail.endColor = edge;
            }
        }

        internal void FrameReveal(float charge, float flight, bool hasPlane, bool rare)
        {
            float open = Mathf.SmoothStep(0, 1, charge);
            float rush = Mathf.SmoothStep(0, 1, Mathf.Clamp01(flight * 2.35f));
            float settle = Mathf.SmoothStep(0, 1, flight);
            float orbit = Mathf.Sin(flight * Mathf.PI);
            float radius = (.3f + 5.9f * open + 1.45f * rush) * (rare ? 1.12f : 1);
            gate.localScale = Vector3.one * radius * 2;
            var rim = revealTint;
            rim.a = open * (1 - .94f * settle) * .68f;
            SetGlow(gateMat, rim);
            if (revealFX != null)
            {
                crest.transform.localScale = Vector3.one * radius * .86f;
                crest.transform.localRotation = Quaternion.Euler(0, 0, (charge + flight) * revealFX.Spin);
                var color = revealFX.Core;
                color.a = open * (1 - settle);
                crest.startColor = crest.endColor = color;
            }
            ringSpinMul = 1 + 5 * open * (1 - rush);
            var cam = stageCam.transform;
            cam.localPosition = new Vector3(-3 + 7 * settle, 7 + 5 * settle, -25 + 4 * open - 3 * orbit);
            cam.LookAt(StageOrigin + new Vector3(0, 4.2f, 0));
            stageCam.fieldOfView = 39 - 6 * open + 8 * orbit;
            if (!hasPlane || charge < 1) return;
            if (!launching)
            {
                launching = true;
                jetPivot.gameObject.SetActive(true);
                foreach (var trail in trails) { trail.Clear(); trail.emitting = true; }
            }
            jetPivot.localPosition = new Vector3(1.5f * orbit, 5 + .94f * orbit, 6 - 9 * rush + 3 * settle);
            jetPivot.localRotation = Quaternion.Euler(5 - 13 * orbit, 193 - 63 * settle, -31 * orbit);
            jetPivot.localScale = Vector3.one * (.28f + .88f * rush - .12f * settle);
        }

        internal void EndReveal()
        {
            if (!revealing) return;
            revealing = launching = false;
            revealFX = null;
            gate.gameObject.SetActive(false);
            crest.enabled = false;
            jetPivot.gameObject.SetActive(true);
            stageCam.transform.localPosition = parkedCamera;
            stageCam.transform.localRotation = parkedRotation;
            stageCam.fieldOfView = parkedFov;
            shockTimer = -1;
            shockRing.gameObject.SetActive(false);
            burstPs.Clear();
            exhaustSparkPs.Clear();
            ApplyThemeColors();
            ResetPose();
        }

        public void TriggerSummonVFX(int rarityLevel)
        {
            // 0=Material, 2=A, 3=S, 4=SSR
            Color col = rarityLevel >= 4 ? new Color(1f, .62f, .16f)
                      : rarityLevel == 3 ? new Color(1f, .86f, .28f)
                      : rarityLevel == 2 ? new Color(.30f, .82f, 1f)
                      : new Color(.48f, .96f, .88f);
            int count = rarityLevel >= 4 ? 72 : rarityLevel == 3 ? 52 : 34;
            TriggerShockwave(col, count);
            if (rarityLevel >= 4)
            {
                Sfx.Summon(1, "Thunder", .42f);
                Sfx.Summon(2, "Choir", .48f);
            }
            else if (rarityLevel == 3)
            {
                Sfx.Summon(1, "Bell", 0.46f);
                Sfx.Summon(2, "WinTone", 0.50f);
            }
            else if (rarityLevel == 2)
            {
                Sfx.Summon(1, "Spark", 0.44f);
                Sfx.Summon(2, "Start", 0.40f);
            }
            else
            {
                Sfx.Summon(1, "Pop", 0.42f);
            }
        }

        // The two menus are mutually exclusive. Reuse the same camera,
        // materials, aircraft cache, particles and flight animation.
        public void SetActive(bool on, bool workshop = false)
        {
            if (inWorkshop != workshop)
            {
                if (revealing) EndReveal();
                inWorkshop = workshop;
                // The workshop background already has a physical turntable.
                lowerPlate.enabled = upperPlate.enabled = !workshop;
                pedestalRoot.localPosition = Vector3.up * (workshop ? WorkshopDeckY : FactoryDeckY);
                pedestalRoot.localScale = Vector3.one * (workshop ? .8f : 1f);
                stageCam.fieldOfView = workshop ? WorkshopFov : FactoryFov;
                stageCam.transform.LookAt(StageOrigin + Vector3.up * (workshop ? 3.55f : 2.5f));
                shockTimer = -1;
                shockRing.gameObject.SetActive(false);
                burstPs.Clear();
                exhaustSparkPs.Clear();
                ResetPose();
            }
            active = on;
            if (stageRoot) stageRoot.gameObject.SetActive(on);
            if (stageCam) stageCam.enabled = on;
            if (!on) ResetPose();
            else if (motes && !motes.isPlaying) motes.Play();
        }

        public void ShowPlane(PlaneData data, bool limited, int star = 1)
        {
            bool themeChanged = isLimited != limited;
            isLimited = limited;
            if (themeChanged)
            {
                ApplyThemeColors();
                TriggerShockwave(limited ? new Color(1f, .62f, .16f) : new Color(.28f, .95f, .88f), 32);
            }

            if (!data || !data.prefab) return;
            int stage = AircraftEvolution.Stage(data.name, star);
            var key = stage == 1 ? data.name : $"{data.name}_T{stage}";
            if (currentModelKey == key && currentModel) return;
            currentModelKey = key;
            currentAsset = data.name;

            if (currentModel) currentModel.SetActive(false);
            trails.Clear();
            flames.Clear();
            flameCores.Clear();
            exhaustSockets.Clear();

            if(displayModels.TryGetValue(key,out var cached))
            {
                currentModel=cached.root;
                modelScaleFactor=cached.scale;
                trails.AddRange(cached.trails);
                flames.AddRange(cached.flames);
                flameCores.AddRange(cached.cores);
                exhaustSockets.AddRange(cached.sockets);
                currentModel.SetActive(true);
                ApplyTrailColors();
                ResetPose();
                return;
            }
            var pc = data.prefab.GetComponent<PlaneController>();
            var src = pc && pc.visual ? pc.visual.gameObject : data.prefab;
            // Giữ nguyên màu gốc của máy bay (KHÔNG gọi Fx.Tint Team.Blue!)
            currentModel = Instantiate(src, jetModelHolder, false);
            AircraftEvolution.Apply(currentModel.transform, data.name, stage);
            currentModel.transform.localPosition = Vector3.zero;
            currentModel.transform.localRotation = Quaternion.identity;
            currentModel.transform.localScale = Vector3.one;

            // Override fog without instantiating every renderer material on each reveal.
            var noFog = new MaterialPropertyBlock();
            noFog.SetFloat("_Fog", 0f);
            foreach (var r in currentModel.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.SetPropertyBlock(noFog);
            }

            // Căn giữa tuyệt đối & chuẩn hóa kích thước theo Mesh local Bounds (chính xác cả khi stage đang inactive!)
            var b = CalcLocalBounds(currentModel);
            float maxExt = Mathf.Max(b.extents.x, b.extents.y, b.extents.z, 0.5f);
            float scale = TargetRadius / maxExt;
            modelScaleFactor = Mathf.Max(scale, 0.05f);
            currentModel.transform.localScale = Vector3.one * scale;
            currentModel.transform.localPosition = -b.center * scale;

            // Gắn lửa phụt 2 lớp ở Engine_Exhaust* & vệt tốc độ ở Wing_Trail*
            foreach (var t in currentModel.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Engine_Exhaust"))
                {
                    exhaustSockets.Add(t);
                    var fl = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Destroy(fl.GetComponent<Collider>());
                    fl.transform.SetParent(t, false);
                    fl.transform.localPosition = Vector3.zero;
                    if (matFlame) fl.GetComponent<Renderer>().sharedMaterial = matFlame;
                    flames.Add(fl.transform);

                    var core = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Destroy(core.GetComponent<Collider>());
                    core.transform.SetParent(t, false);
                    core.transform.localPosition = Vector3.zero;
                    if (matParticle) core.GetComponent<Renderer>().sharedMaterial = matParticle;
                    flameCores.Add(core.transform);
                }
                if (t.name.StartsWith("Wing_Trail"))
                {
                    var tr = new GameObject("LoopTrail").AddComponent<TrailRenderer>();
                    tr.transform.SetParent(t, false);
                    if (matTrail) tr.sharedMaterial = matTrail;
                    tr.time = 0.55f;
                    tr.startWidth = 0.28f;
                    tr.endWidth = 0.02f;
                    tr.minVertexDistance = 0.35f;
                    tr.emitting = false;
                    tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    trails.Add(tr);
                }
            }

            displayModels[key]=new DisplayModel{root=currentModel,scale=modelScaleFactor,
                rig=stage>1 ? SpecialistRig.Find(currentModel.transform,AircraftEvolution.Sweep(data.name,stage)) : null,
                trails=trails.ToArray(),flames=flames.ToArray(),cores=flameCores.ToArray(),sockets=exhaustSockets.ToArray()};
            ApplyTrailColors();
            ResetPose();
        }

        public void PreviewDeployment(bool open)
        {
            if (!currentModel || !displayModels.TryGetValue(currentModelKey,out var display) || display.rig==null) return;
            display.rig.PreviewDeployment(open);
        }

        static Bounds CalcLocalBounds(GameObject root)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            bool has = false;
            Bounds res = new(Vector3.zero, Vector3.zero);
            var rootInv = root.transform.worldToLocalMatrix;
            foreach (var mf in filters)
            {
                if (!mf || !mf.sharedMesh) continue;
                var m = rootInv * mf.transform.localToWorldMatrix;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    var pt = m.MultiplyPoint3x4(corner);
                    if (!has) { res = new Bounds(pt, Vector3.zero); has = true; }
                    else res.Encapsulate(pt);
                }
            }
            return has ? res : new Bounds(Vector3.zero, Vector3.one * 4f);
        }

        void ApplyThemeColors()
        {
            if (isLimited)
            {
                SetToonProps(matBase, new Color(.22f, .14f, .12f), .95f, 80f, new Color(.26f, .10f, .02f));
                SetToonProps(matDeck, new Color(.10f, .06f, .09f), .6f, 50f, new Color(.14f, .05f, .01f));
                SetGlow(matRingIn, new Color(1f, .76f, .24f, .95f));
                SetGlow(matRingMid, new Color(1f, .44f, .10f, .78f));
                SetGlow(matRingOut, new Color(1f, .86f, .32f, .62f));
                SetGlow(matBeam, new Color(1f, .52f, .12f, .16f));
                SetGlow(matFlame, new Color(1f, .62f, .18f, .95f));
                SetGlow(matParticle, new Color(1f, .78f, .26f, .92f));
                if (motes)
                {
                    var main = motes.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .88f, .42f), new Color(1f, .44f, .14f));
                }
            }
            else
            {
                SetToonProps(matBase, new Color(.13f, .25f, .31f), .85f, 65f, new Color(.02f, .12f, .14f));
                SetToonProps(matDeck, new Color(.07f, .14f, .21f), .55f, 45f, new Color(.01f, .08f, .10f));
                SetGlow(matRingIn, new Color(.24f, .92f, .84f, .92f));
                SetGlow(matRingMid, new Color(.22f, .72f, .98f, .75f));
                SetGlow(matRingOut, new Color(.48f, .98f, .90f, .58f));
                SetGlow(matBeam, new Color(.20f, .86f, .82f, .14f));
                SetGlow(matFlame, new Color(.35f, .95f, 1f, .92f));
                SetGlow(matParticle, new Color(.45f, .98f, .92f, .88f));
                if (motes)
                {
                    var main = motes.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(.52f, 1f, .92f), new Color(.28f, .78f, 1f));
                }
            }
            ApplyTrailColors();
        }

        void ApplyTrailColors()
        {
            Color c0 = isLimited ? new Color(1f, .86f, .35f, .95f) : new Color(.45f, .98f, .92f, .95f);
            Color c1 = isLimited ? new Color(1f, .32f, .08f, 0f) : new Color(.18f, .72f, 1f, 0f);
            foreach (var tr in trails)
            {
                if (!tr) continue;
                tr.startColor = c0;
                tr.endColor = c1;
            }
        }

        static void SetGlow(Material m, Color c)
        {
            if (m && m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        public void DragOrbit(Vector2 delta)
        {
            if (looping) return;
            yaw -= delta.x * 0.42f;
            pitch = Mathf.Clamp(pitch + delta.y * 0.28f, -48f, 58f);
            yawVel = -delta.x * 2.2f;
            heldAt = Time.unscaledTime;
        }

        public void TriggerFlyLoop()
        {
            if (!active || looping || !currentModel) return;
            looping = true;
            loopTime = 0f;
            apexSoundPlayed = false;
            ringSpinMul = 3.6f;
            foreach (var tr in trails) if (tr) { tr.Clear(); tr.emitting = true; }
            TriggerShockwave(isLimited ? new Color(1f, .68f, .20f) : new Color(.35f, .98f, .92f), 42);
            // Chỉ phát tiếng động cơ phản lực sạch sẽ, không chồng nhiều âm ồn
            Sfx.PlayUI("Dash", 0.45f);
            Sfx.PlayUI("Nitro", 0.34f);
        }

        void EmitExhaustSparks(Vector3 jetFwd, bool boosting)
        {
            if (!exhaustSparkPs || exhaustSockets.Count == 0) return;
            Color primary = revealing ? revealFX?.Core ?? revealTint : isLimited ? new Color(1f, .68f, .18f) : new Color(.36f, .98f, 1f);
            Color hotCore = new Color(1f, .97f, .82f);
            int perSocket = boosting ? 4 : 1;
            float baseSpeed = boosting ? 22f : 7.5f;
            foreach (var ex in exhaustSockets)
            {
                if (!ex) continue;
                for (int i = 0; i < perSocket; i++)
                {
                    var spread = Random.insideUnitSphere * (boosting ? 3.2f : 1.1f);
                    var vel = -jetFwd * (baseSpeed + Random.Range(0f, boosting ? 12f : 4f)) + spread;
                    exhaustSparkPs.Emit(new ParticleSystem.EmitParams
                    {
                        position = ex.position + spread * 0.08f,
                        velocity = vel,
                        startColor = (i == 0 && boosting) ? hotCore : primary,
                        startSize = boosting ? Random.Range(0.24f, 0.58f) : Random.Range(0.14f, 0.30f),
                        startLifetime = boosting ? Random.Range(0.16f, 0.34f) : Random.Range(0.14f, 0.28f)
                    }, 1);
                }
            }
        }

        public void ResetPose()
        {
            if(inWorkshop)
            {
                heldAt = Time.unscaledTime - 1.6f;
                stageCam.fieldOfView = WorkshopFov;
                exhaustSparkPs.Clear();
            }
            looping = false;
            loopTime = 0f;
            ringSpinMul = 1f;
            yaw = IdleYaw;
            pitch = IdlePitch;
            yawVel = 0f;
            if (jetPivot)
            {
                jetPivot.localPosition = jetBaseLocal;
                jetPivot.localRotation = Quaternion.Euler(pitch, yaw, 0);
                jetPivot.localScale = Vector3.one;
            }
            foreach (var tr in trails) if (tr) { tr.emitting = false; tr.Clear(); }
        }

        Vector3Int previewState;
        void Update()
        {
            if (!active) return;
            FlightGraphics.Preview(stageCam,OutputTexture,TexW,TexH,ref previewState);
            float dt = Time.unscaledDeltaTime;
            if (inWorkshop)
            {
                // Follow the flight in a wider frame, including a steep manual orbit.
                float rest = WorkshopFov + Mathf.SmoothStep(0, 12, Mathf.Abs(pitch - IdlePitch) / 46);
                float fov = looping ? 52f : rest;
                stageCam.fieldOfView = Mathf.Lerp(stageCam.fieldOfView, fov,
                    1f - Mathf.Exp(-(looping ? 13f : 6f) * dt));
            }
            float t = Time.unscaledTime;

            // Sóng xung kích bung nở trên bệ phóng
            if (shockTimer >= 0f && shockRing)
            {
                shockTimer += dt;
                float sp = Mathf.Clamp01(shockTimer / 0.58f);
                float ease = 1f - Mathf.Pow(1f - sp, 3f);
                shockRing.localScale = Vector3.one * Mathf.Lerp(6f, 24.5f, ease);
                var sc = shockColor; sc.a = (1f - sp) * 0.92f;
                SetGlow(matShock, sc);
                if (sp >= 1f) { shockTimer = -1f; shockRing.gameObject.SetActive(false); }
            }

            // Vòng năng lượng bệ phóng xoay liên tục (tăng tốc khi máy bay cất cánh)
            ringSpinMul = Mathf.Lerp(ringSpinMul, looping ? 2.8f : 1f, 1f - Mathf.Exp(-5f * dt));
            if (ringInner) ringInner.Rotate(0, 0, -28f * ringSpinMul * dt, Space.Self);
            if (ringMid) ringMid.Rotate(0, 0, 18f * ringSpinMul * dt, Space.Self);
            if (ringOuter) ringOuter.Rotate(0, 0, -11f * ringSpinMul * dt, Space.Self);
            if (beamRoot) beamRoot.localScale = Vector3.one * (1f + Mathf.Sin(t * 2.3f) * 0.04f);

            // Billboard lửa động cơ 2 lớp hướng về camera (bù tỉ lệ model để mọi phi cơ đều rõ nét)
            var camPos = stageCam ? stageCam.transform.position : StageOrigin;
            float invScale = 1f / modelScaleFactor;
            float flameWorldSize = looping || launching ? (2.8f + 0.75f * Mathf.Sin(t * 48f)) : (1.15f + 0.24f * Mathf.Sin(t * 22f));
            foreach (var fl in flames)
            {
                if (!fl) continue;
                fl.LookAt(camPos);
                fl.localScale = Vector3.one * (flameWorldSize * invScale);
            }
            foreach (var core in flameCores)
            {
                if (!core) continue;
                core.LookAt(camPos);
                core.localScale = Vector3.one * (flameWorldSize * 0.52f * invScale);
            }

            if (revealing)
            {
                exhaustEmitAcc += dt;
                if (launching && exhaustEmitAcc >= .04f)
                {
                    exhaustEmitAcc = 0;
                    EmitExhaustSparks(jetPivot.forward, true);
                }
                return;
            }
            if (looping)
            {
                loopTime += dt;
                float raw = Mathf.Clamp01(loopTime / LoopDuration);
                float u = raw * raw * (3f - 2f * raw);
                float theta = u * Mathf.PI * 2f;

                Vector3 pos = SampleLoopPos(theta);
                Vector3 nextPos = SampleLoopPos(Mathf.Min(theta + 0.06f, Mathf.PI * 2f));
                Vector3 fwd = (nextPos - pos);
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.right;
                fwd.Normalize();

                // Nghiêng cánh tự nhiên theo hướng lượn (bank roll)
                float bank = Mathf.Sin(theta) * -38f;
                var lookRot = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(0, 0, bank);

                jetPivot.localPosition = pos;
                jetPivot.localRotation = Quaternion.Slerp(jetPivot.localRotation, lookRot, 1f - Mathf.Exp(-14f * dt));
                float pulse = 1f + Mathf.Sin(raw * Mathf.PI) * 0.06f;
                jetPivot.localScale = Vector3.one * pulse;

                // Bắn chùm tia lửa kéo vệt dài liên tục từ từng ống xả
                exhaustEmitAcc += dt;
                if (exhaustEmitAcc >= 0.018f)
                {
                    exhaustEmitAcc = 0f;
                    EmitExhaustSparks(jetPivot.forward, true);
                }

                // Tiếng động cơ lướt qua đỉnh vòng bay
                if (!apexSoundPlayed && raw >= 0.44f)
                {
                    apexSoundPlayed = true;
                    Sfx.PlayUI("Fly", 0.42f);
                }

                if (raw >= 1f)
                {
                    looping = false;
                    foreach (var tr in trails) if (tr) tr.emitting = false;
                    TriggerShockwave(isLimited ? new Color(1f, .62f, .18f) : new Color(.32f, .96f, .90f), 46);
                    // Phụt hơi thủy lực/khói đáp vòng quanh bệ phóng
                    if (burstPs)
                    {
                        Vector3 landPos = pedestalRoot.TransformPoint(Vector3.up * .75f);
                        for (int i = 0; i < 20; i++)
                        {
                            float ang = (i / 20f) * Mathf.PI * 2f;
                            burstPs.Emit(new ParticleSystem.EmitParams
                            {
                                position = landPos + new Vector3(Mathf.Cos(ang) * 3.4f, 0, Mathf.Sin(ang) * 3.4f),
                                velocity = new Vector3(Mathf.Cos(ang) * 9.5f, Random.Range(0.4f, 2.2f), Mathf.Sin(ang) * 9.5f),
                                startColor = new Color(.92f, .97f, 1f, .55f),
                                startSize = Random.Range(0.85f, 1.55f),
                                startLifetime = Random.Range(0.35f, 0.65f)
                            }, 1);
                        }
                    }
                    Sfx.PlayUI("Hiss", 0.30f);
                    heldAt = t - 3f; // về tư thế trưng bày mượt mà
                }
                return;
            }

            // Chế độ trưng bày: kéo xoay 360° hoặc tự trôi lơ lửng chậm rãi
            bool idle = t > heldAt + 2.6f;
            if (idle)
            {
                yawVel = Mathf.Lerp(yawVel, -14f, 1f - Mathf.Exp(-2f * dt));
                pitch = Mathf.Lerp(pitch, IdlePitch, 1f - Mathf.Exp(-2.2f * dt));
            }
            else
            {
                yawVel = Mathf.Lerp(yawVel, 0f, 1f - Mathf.Exp(-3.5f * dt));
            }
            yaw += yawVel * dt;

            float bob = Mathf.Sin(t * 1.8f) * 0.42f;
            float sway = idle ? Mathf.Sin(t * 1.25f) * 4.5f : 0f;
            jetPivot.localPosition = Vector3.Lerp(jetPivot.localPosition, jetBaseLocal + Vector3.up * bob, 1f - Mathf.Exp(-8f * dt));
            jetPivot.localRotation = Quaternion.Slerp(jetPivot.localRotation, Quaternion.Euler(pitch, yaw, sway), 1f - Mathf.Exp(-9f * dt));
            jetPivot.localScale = Vector3.Lerp(jetPivot.localScale, Vector3.one * hoverScale, 1f - Mathf.Exp(-10f * dt));

            // Tia lửa nổ nhẹ ở bô ngay cả khi đang đỗ trên bệ phóng để máy bay luôn sống động
            idleSparkAcc += dt;
            if (idleSparkAcc >= 0.055f)
            {
                idleSparkAcc = 0f;
                EmitExhaustSparks(jetPivot.forward, false);
            }
        }

        Vector3 SampleLoopPos(float theta)
        {
            // Quỹ đạo 3D ngoạn mục gọn trong khung RenderTexture: lượn phải-trước → vút lên → lượn trái-sau → đáp êm xuống bệ
            float x = Mathf.Sin(theta) * 8.4f;
            float y = jetBaseLocal.y + (1f - Mathf.Cos(theta)) * 2.2f + Mathf.Sin(theta * 2f) * 0.65f;
            float z = -Mathf.Sin(theta * 0.5f) * 4.5f + Mathf.Sin(theta) * 1.1f;
            return new Vector3(x, y, z);
        }

        void OnDestroy()
        {
            if (stageRoot) Destroy(stageRoot.gameObject);
            if (OutputTexture) { OutputTexture.Release(); Destroy(OutputTexture); }
            Destroy(matBase); Destroy(matDeck);
            Destroy(matRingIn); Destroy(matRingMid); Destroy(matRingOut);
            Destroy(gateMat);
            Destroy(matBeam); Destroy(matFlame); Destroy(matTrail); Destroy(matParticle); Destroy(matShock);
        }
    }

    /// Bắt thao tác chuột trên khung 3D Nhà Máy: kéo = xoay 360°, click ngắn = bay 1 vòng 3D.
    public sealed class FactoryViewportInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public FactoryStage3D stage;
        Vector2 downPos;
        bool dragged;

        public void OnPointerDown(PointerEventData e)
        {
            downPos = e.position;
            dragged = false;
        }

        public void OnDrag(PointerEventData e)
        {
            if ((e.position - downPos).sqrMagnitude > 64f) dragged = true;
            stage?.DragOrbit(e.delta);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!dragged) stage?.TriggerFlyLoop();
        }
    }
}
