using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BayBay
{
    /// Kỹ năng riêng của từng máy bay khi đua. Đua không có máu nên mỗi kỹ năng đổi thành tăng tốc, phòng thủ hoặc cản đối thủ.
    public partial class RaceManager
    {
        public static readonly Dictionary<SkillId, (float cooldown, string note)> SkillInfo = new()
        {
            [SkillId.Roll]=(7,"Né theo hướng, tránh đòn trong 0,48s."),
            [SkillId.Guard]=(8,"Gia cố giáp chống va chạm 1,5s."),
            [SkillId.Dive]=(14,"Lao nhanh và né đòn 0,5s."),
            [SkillId.Overdrive]=(16,"Tăng tốc và giảm hồi Q."),
            [SkillId.Scope]=(16,"Quét phía trước, phá ẩn thân."),
            [SkillId.Slash]=(13,"Chém đối thủ cách dưới 48m."),
            [SkillId.Absorb]=(19,"Nhận khiên và nạp tăng tốc."),
            [SkillId.Ram]=(16,"Húc văng đối thủ phía trước."),
            [SkillId.VoidPulse]=(16,"Gây nhiễu mục tiêu trước mặt."),
            [SkillId.Link]=(19,"Làm sạch và bảo vệ khi bay."),
            [SkillId.Thermal]=(20,"Nhận giáp và đốt làn sau."),
            [SkillId.Blades]=(14,"Phi đao làm lệch tay lái."),
            [SkillId.Resonate]=(19,"Tạo khiên và đẩy đối thủ gần."),
            [SkillId.Prism]=(17,"Tăng tốc và tạo khiên."),
            [SkillId.Falcon]=(36,"Tăng tốc liên tục trong 5s."),
            [SkillId.Meteor]=(38,"Bắn phá đường đua phía trước."),
            [SkillId.Fortress]=(38,"Chống đòn và va chạm 6s."),
            [SkillId.Judgment]=(38,"Xuyên hàng, làm xoay đối thủ."),
            [SkillId.Hive]=(36,"Giải hiệu ứng và tăng tốc 4s."),
            [SkillId.Reaper]=(36,"Lướt và hất các xe gần."),
            [SkillId.Night]=(37,"Làm tối tầm nhìn và rải mìn."),
            [SkillId.Frenzy]=(36,"Tên lửa đuổi 3 đối thủ."),
            [SkillId.Abyss]=(40,"Xuyên chướng ngại và ẩn 4s."),
            [SkillId.SideSlip] = (14, "Đổi làn theo hướng lái, bấm lại trong 2 giây để quay về."),
            [SkillId.BladeNet] = (18, "Giảm 35% khả năng bẻ lái của đối thủ phía trước trong 1,5 giây."),
            [SkillId.TwinWave] = (18, "Hai sóng đẩy ngang đối thủ trong 120 m phía trước."),
            [SkillId.Gravity] = (24, "Tạo vùng giảm 30% tốc độ phía trước sau 0,8 giây."),
            [SkillId.Echo] = (20, "Hai bản sao đỡ tên lửa, nam châm và UFO trong 4 giây."),
            [SkillId.Corridor] = (22, "Qua cổng tăng 30% tốc độ và miễn làm chậm 2,5 giây."),
            [SkillId.Dash] = (14, "Phụt tới 1,2 giây và né mọi đòn trong chốc lát."),
            [SkillId.Missiles] = (22, "Bắn tên lửa vào đối thủ gần nhất phía trước."),
            [SkillId.Shield] = (20, "Đỡ mọi đòn trong 3,5 giây."),
            [SkillId.BombRun] = (22, "Rải bom dọc làn trước mặt, ai bay vào sẽ xoay vòng."),
            [SkillId.RailShot] = (20, "Bắn xuyên mọi đối thủ thẳng hàng phía trước."),
            [SkillId.Cloak] = (22, "Tàng hình 4 giây: bay nhanh hơn, tên lửa không bám được."),
            [SkillId.HealPulse] = (18, "Gỡ trạng thái xấu và tăng tốc 1,5 giây."),
            [SkillId.Emp] = (20, "Làm chậm và tắt tăng tốc của đối thủ quanh mình."),
            [SkillId.Barrage] = (24, "Bắn rốc-két vào 2 đối thủ gần nhất phía trước."),
            [SkillId.Mines] = (20, "Thả 3 quả thủy lôi chắn ngang đường phía sau."),
            [SkillId.PhaseShift] = (20, "Phụt tới rồi tàng hình 2,5 giây."),
            [SkillId.Disrupt] = (20, "Làm chậm, phá tàng hình và tắt tăng tốc của đối thủ phía trước."),
            [SkillId.RepairLink] = (18, "Gỡ trạng thái xấu và tăng tốc 1,8 giây."),
            [SkillId.Sanctuary] = (22, "Khiên 2,5 giây và gỡ trạng thái xấu."),
            [SkillId.Volley] = (26, "Bắn rốc-két vào 3 đối thủ gần nhất phía trước."),
            [SkillId.Apocalypse] = (28, "Báo trước rồi dội 3 đợt nổ kín mặt đường phía trước."),
        };
        /// Đếm để kiểm thử.
        public int Hits, SkillsUsed;
        const float FirstReady = 6; // vừa xuất phát chưa dùng được

        /// Đối thủ đang tàng hình thì không vẽ.
        public bool HiddenFromMe(Racer r) => r.parked || r.Cloaked && Me != null && Foe(Me, r) && MatchManager.I.State == MatchState.Playing;

        float Ahead(Racer r, Racer o) => o.total - r.total;
        IEnumerable<Racer> Targets(Racer r, float reach) => Racers.Where(o => Foe(r, o) && !o.Cloaked && !o.parked && Ahead(r, o) > 0 && Ahead(r, o) < reach).OrderBy(o => o.total);

        int MaskFor(Racer r, SkillId id)
        {
            IEnumerable<Racer> hit = id switch
            {
                SkillId.Slash or SkillId.Ram => Targets(r,48).Take(1),
                SkillId.Scope => Racers.Where(o=>Foe(r,o) && Ahead(r,o)>0 && Ahead(r,o)<280),
                SkillId.Resonate or SkillId.Reaper or SkillId.Night => Racers.Where(o=>Foe(r,o) && Mathf.Abs(Ahead(r,o))<85),
                SkillId.Judgment => Targets(r,380).Where(o=>Mathf.Abs(o.lat-r.lat)<10),
                SkillId.Frenzy => Targets(r,380).Take(3),
                SkillId.Blades or SkillId.VoidPulse or SkillId.BladeNet or SkillId.TwinWave => Targets(r,120),
                SkillId.Missiles => Targets(r, 380).Take(1),
                SkillId.Barrage => Targets(r, 300).Take(2),
                SkillId.Volley => Targets(r, 340).Take(3),
                SkillId.RailShot => Targets(r, 320).Where(o => Mathf.Abs(o.lat - r.lat) < 7),
                SkillId.Emp => Racers.Where(o => Foe(r, o) && Mathf.Abs(Ahead(r, o)) < 65),
                SkillId.Disrupt => Racers.Where(o => Foe(r, o) && Ahead(r, o) > 0 && Ahead(r, o) < 140),
                _ => Enumerable.Empty<Racer>()
            };
            return hit.Aggregate(0, (m, o) => m | 1 << o.slot);
        }
        static bool NeedsTarget(SkillId id) => id is SkillId.Slash or SkillId.Ram or SkillId.Scope or SkillId.Blades or SkillId.VoidPulse or SkillId.Frenzy or SkillId.Judgment or SkillId.TwinWave or SkillId.Missiles or SkillId.Barrage or SkillId.Volley or SkillId.RailShot or SkillId.Emp or SkillId.Disrupt;

        public void UseSkill(Racer r, int i)
        {
            if (r.Finished || Clock < (i==3?30:FirstReady) || r.CooldownLeft(i) > 0) return;
            var id = r.plane.Skill(i).id; int mask = MaskFor(r, id);
            if (mask == 0 && NeedsTarget(id)) { Tell(r, id == SkillId.RailShot ? "Hãy bay thẳng hàng với đối thủ phía trước" : id == SkillId.Emp ? "Không có đối thủ ở gần" : "Chưa có đối thủ ở gần phía trước"); return; }
            SkillsUsed++; if (i != 1 || Time.time >= r.reverseUntil) r.readyAt[i] = Time.time + Duration(r,i);
            var a = new RaceAct { from = (byte)r.slot, item = (byte)(RaceAct.Skill + (int)id), mask = i==2?(byte)(r.plane.command+1):(byte)mask, id = nextId * 8 + r.slot, s = r.total, lat = r.lat };
            nextId += 3;                // thủy lôi cần ba số riêng
            Do(a); NetGame.I?.SendAct(a);
        }

        /// Thời gian chờ để hiện trên màn hình, kể cả lúc vừa xuất phát.
        public static float Duration(Racer r,int i) => i==3 ? Mathf.Max(36,SkillInfo[r.plane.Skill(i).id].cooldown) : SkillInfo[r.plane.Skill(i).id].cooldown;
        public float SkillWait(Racer r, int i) => Mathf.Max(r.CooldownLeft(i), (i==3?30:FirstReady) - Clock);

        public bool WantsSkill(Racer r, int i)
        {
            if (SkillWait(r, i) > 0) return false;
            var id = r.plane.Skill(i).id; bool straight = Mathf.Abs(Track.Bend(r.total, r.speed * 1.4f)) < .4f && !r.Drifting;
            return id switch
            {
                SkillId.BladeNet or SkillId.SideSlip or SkillId.Corridor or SkillId.Dash or SkillId.PhaseShift or SkillId.HealPulse or SkillId.RepairLink => straight,
                SkillId.Cloak => r.rank > 1 && straight,
                SkillId.Echo or SkillId.Shield or SkillId.Sanctuary => shots.Any(s => s.to == r) || Random.value < .15f,
                SkillId.Mines => Racers.Any(o => Foe(r, o) && Ahead(r, o) < -8 && Ahead(r, o) > -120),
                SkillId.BombRun => Targets(r, 110).Any(o => Mathf.Abs(o.lat - r.lat) < 9),
                SkillId.Gravity or SkillId.Apocalypse => Targets(r, 130).Any(o => Ahead(r, o) > 12),
                _ => NeedsTarget(id) ? MaskFor(r,id)!=0 : straight || i==2
            };
        }

        /// Trúng kỹ năng: chỉ máy đang lái nạn nhân mới quyết định.
        void Hurt(Racer v, float spin)
        {
            if (!v.local || v.Finished) return;
            bool shield = v.Shielded;
            bool ok = v.SkillSpin(spin); if (ok) Hits++;
            if (!ok && shield) { Tell(v, "Khiên đã đỡ đòn"); Fx.Ring(v.Pos, Color.white, 9, .3f); }
        }

        void Rocket(Racer r, Racer to, float delay, float spin) => later.Add((r, Time.time + delay, () =>
        {
            var g = Instantiate(MatchManager.I.config.missileModel).transform; g.localScale = Vector3.one * 2; Fx.Tint(g, r.plane.team);
            shots.Add(new Shot { t = g, from = r, to = to, s = r.total, lat = r.lat, time = Mathf.Clamp(Ahead(r, to) / 130, .8f, 2.4f), spin = spin, skill = true });
            Sfx.Play("Rocket", r.Pos, .5f); if(to==Me)Sfx.PlayUI("Incoming");
        }));

        /// Vùng nổ trên mặt đường; mỗi máy tự xét những chiếc mình lái lúc nổ.
        void Blast(Racer r, float s, float lat, float along, float wide, float delay, float spin, float size)
        {
            var p = Track.Point(s, lat);
            Fx.Warning(p, Mathf.Min(along, wide), delay);
            later.Add((r, Time.time + delay, () =>
            {
                Fx.Explosion(p, size);
                foreach (var o in Racers) if (Foe(r, o) && Mathf.Abs(Along(o.total, s)) < along && Mathf.Abs(o.lat - lat) < wide) Hurt(o, spin);
            }));
        }

        void DoSkill(RaceAct a)
        {
            var id = (SkillId)(a.item - RaceAct.Skill); if (!SkillInfo.ContainsKey(id)) return;
            var r = Racers[a.from];
            int slot=0;
            while(slot<4 && r.plane.Skill(slot).id!=id)slot++;
            if(slot==4)return;
            var hit = Racers.Where(o => slot!=2 && (a.mask >> o.slot & 1) != 0).ToArray(); var color = GameConfig.TeamColor(r.plane.team);
            var title = r.plane.Skill(slot).title;
            if (r == Me || hit.Contains(Me) || id == SkillId.Apocalypse) HUD.I.Feed($"{r.plane.DisplayName}  dùng  {title}", color);
            r.plane.RaceSkillPose(id, hit.Length > 0 ? hit[0].plane : r.plane);
            r.plane.SkillFeedback(id);
            switch (id)
            {
                case SkillId.Roll: case SkillId.Guard:
                    r.plane.ManeuverPose(a.mask-1);
                    if(r.local)
                    {
                        if(id==SkillId.Guard)r.Guard(1.5f);
                        else { r.Evade(a.mask-1); if(r.plane.data.airRole==AirRole.Support)r.Guard(.9f); }
                    }
                    break;
                case SkillId.Dive: case SkillId.Overdrive: case SkillId.Falcon:
                    if(r.local){r.StartMini(id==SkillId.Falcon?5:1.6f);if(id==SkillId.Overdrive)r.readyAt[0]-=6;else r.Dodge(.5f);}break;
                case SkillId.Scope: case SkillId.VoidPulse:
                    foreach(var o in hit){Fx.Beam(r.Pos,o.Pos,color);if(o.local)o.Jam(id==SkillId.Scope?1:2);}break;
                case SkillId.Slash: case SkillId.Ram: case SkillId.Reaper:
                    if(r.local && id!=SkillId.Slash)r.StartMini(1);
                    foreach(var o in hit){Fx.Beam(r.Pos,o.Pos,color);Hurt(o,1);}break;
                case SkillId.Absorb: case SkillId.Prism: case SkillId.Link: case SkillId.Hive: case SkillId.Resonate: case SkillId.Thermal:
                    if(r.local){r.Guard(id==SkillId.Prism?1.5f:2.6f);
                        if(id==SkillId.Hive || id==SkillId.Link)r.Cleanse();
                        if(id==SkillId.Hive || id==SkillId.Prism || id==SkillId.Absorb)r.StartMini(id==SkillId.Hive?4:1);}
                    if(id==SkillId.Thermal)Blast(r,a.s-15,a.lat,15,8,.25f,.9f,2);
                    foreach(var o in hit)if(o.local)o.Displace(false,a.lat);
                    break;
                case SkillId.Abyss: case SkillId.Fortress:
                    r.phaseEnd=Time.time+(id==SkillId.Abyss?4:6);
                    if(r.local){r.Guard(r.phaseEnd-Time.time);if(id==SkillId.Abyss)r.StartCloak(4);}break;
                case SkillId.Night:
                    foreach(var o in hit)if(o.local && !o.Shielded)o.Ink();
                    goto case SkillId.Mines;
                case SkillId.SideSlip: if (r.local) r.ShiftLane(); break;
                case SkillId.Echo: r.plane.Split(true); break;
                case SkillId.Gravity: StartCoroutine(RaceWell(r,a.s+116,a.lat)); break;
                case SkillId.Corridor:
                    r.plane.Split(true);
                    for (int j=1;j<=3;j++) StartCoroutine(RaceGate(r,a.s+40*j,a.lat));
                    break;
                case SkillId.BladeNet:
                    r.phaseEnd=Time.time+3;
                    if(r.local){r.Dodge(3);r.StartMini(3);}
                    goto case SkillId.Blades;
                case SkillId.Blades: case SkillId.TwinWave:
                    foreach (var o in hit)
                    {
                        bool blades = id != SkillId.TwinWave;
                        Fx.Beam(r.Pos,o.Pos,blades ? PlaneController.Lime : Color.cyan);
                        Fx.Ring(o.Pos,blades ? PlaneController.Lime : Color.cyan,8,.5f);
                        if (o.local && o.Displace(blades,a.lat)) Hits++;
                    }
                    break;
                case SkillId.Dash:
                    if (r.local) { r.StartMini(1.2f); r.Dodge(.8f); }
                    Fx.Ring(r.Pos, color, 9, .35f); break;
                case SkillId.PhaseShift:
                    if (r.local) { r.StartMini(.9f); r.Dodge(.6f); r.StartCloak(2.5f); }
                    Fx.Smoke(r.Pos, new Color(.55f, .3f, 1, .6f), 14, 2); break;
                case SkillId.Cloak:
                    if (r.local) r.StartCloak(4);
                    Fx.Smoke(r.Pos, new Color(.75f, .7f, 1, .6f), 14, 2); break;
                case SkillId.Shield:
                    if (r.local) r.Guard(3.5f);
                    Fx.Ring(r.Pos, color, 10, .4f); break;
                case SkillId.Frenzy: case SkillId.Missiles: case SkillId.Barrage: case SkillId.Volley:
                    for (int k = 0; k < hit.Length; k++)
                    {
                        Rocket(r, hit[k], .1f + k * .15f, id == SkillId.Missiles ? 1.1f : .8f);
                        if (hit[k] == Me) HUD.I.RaceToast("Tên lửa đang bám theo bạn!");
                    }
                    break;
                case SkillId.Judgment: case SkillId.RailShot:
                    var f = Quaternion.Euler(0, Track.Yaw(r.total), 0) * Vector3.forward; Vector3 from = r.Pos;
                    foreach (var o in hit) { Fx.Beam(from, o.Pos, color); Fx.Spark(o.Pos, Color.white, 14, 9); from = o.Pos; Hurt(o, 1); }
                    Fx.Beam(from, from + f * 60, color); break;
                case SkillId.Emp: case SkillId.Disrupt:
                    var violet = new Color(.68f, .35f, 1);
                    if (id == SkillId.Emp) Fx.Pulse(r.Pos, violet, 60, .55f);
                    foreach (var o in hit)
                    {
                        if (id == SkillId.Disrupt) Fx.Beam(r.Pos, o.Pos, violet);
                        Fx.Spark(o.Pos, violet, 12, 8);
                        if (o.local && o.Jam(2)) Tell(o, "Bị nhiễu, máy bay chậm lại!");
                    }
                    break;
                case SkillId.HealPulse: case SkillId.RepairLink: case SkillId.Sanctuary:
                    var green = new Color(.4f, 1, .7f); Fx.Pulse(r.Pos, green, 45, .6f);
                    if (!r.local || r.Finished) break;
                    r.Cleanse();
                    if (id == SkillId.Sanctuary) {r.Guard(3);r.EnterLight();} else r.StartMini(id == SkillId.HealPulse ? 1.5f : 1.8f);
                    break;
                case SkillId.Mines:
                    for (int k = 0; k < 3; k++) DropMine(a.id + k * 8, a.from, a.s - 12, Mathf.Clamp(a.lat + (k - 1) * 11, -18, 18));
                    break;
                case SkillId.BombRun:
                    for (int k = 0; k < 6; k++) Blast(r, a.s + 50 + k * 24, a.lat, 12, 9, .45f + k * .1f, 1, 1.6f);
                    break;
                case SkillId.Apocalypse:
                    for(int j=0;j<6;j++) Blast(r,a.s-18+20*j,a.lat,14,9,.3f+j*.25f,.8f,1.7f);
                    goto case SkillId.Meteor;
                case SkillId.Meteor:
                    for (int k = 0; k < 3; k++) Blast(r, a.s + 110 + k * 65, 0, 22, RaceTrack.Half, 1 + k * .3f, 1.2f, 3.2f);
                    if (Foe(r, Me) && Ahead(r, Me) > 0 && Ahead(r, Me) < 160) HUD.I.RaceToast("Bom sắp dội xuống, bật khiên hoặc phanh lại!");
                    break;
            }
        }

        Material mineMat, mineGlow;
        void DropMine(int id, int owner, float s, float lat)
        {
            mineMat = mineMat ? mineMat : RaceTrack.Colored(MatchManager.I.config, new Color(.2f, .2f, .28f), .05f);
            mineGlow = mineGlow ? mineGlow : RaceTrack.Colored(MatchManager.I.config, new Color(1, .25f, .15f), 1.6f);
            var g = new GameObject("RaceMine").transform; g.position = Track.Point(s, lat);
            RaceTrack.Cube(g, Vector3.zero, Vector3.one * 3, mineMat, PrimitiveType.Sphere);
            foreach (var d in new[] { Vector3.up, Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) RaceTrack.Cube(g, d * 1.6f, Vector3.one * .9f, mineGlow, PrimitiveType.Sphere);
            peels.Add(new Peel { t = g, id = id, owner = owner, s = s, lat = lat, born = Time.time });
        }
    }
}
