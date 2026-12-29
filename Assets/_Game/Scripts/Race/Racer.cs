using System.IO;
using UnityEngine;

namespace BayBay
{
    public enum RaceItem : byte { None, N2O, Missile, Banana, Magnet, Shield, Ink, Lightning, Ufo }

    /// Một tay đua: cách bay kiểu đua thùng (drift tích N2O) cùng trạng thái đạo cụ.
    /// Máy nào lái chiếc nào thì máy đó tính đường bay và quyết định nó có trúng đòn hay không.
    public partial class Racer
    {
        public const int MaxNitro = 2;
        const float NitroTime = 2.8f, MiniTime = .6f;

        public readonly PlaneController plane;
        public readonly int slot;
        public readonly float top, turn, charge;
        public bool local = true, bot;
        /// Đã bị loại khỏi ải viễn chinh: đứng ngoài cuộc đua.
        public bool parked;

        // --- Điều khiển ---
        public float steer;            // [-1, 1]
        public bool gas, gasDown, brake, drift, use, swap, reset;
        public readonly bool[] skill = new bool[4];
        /// Lúc kỹ năng dùng lại được, tính bằng Time.time.
        public readonly float[] readyAt = new float[4];
        public float CooldownLeft(int i) => Mathf.Max(0, (i==1 && Now<reverseUntil ? slipReady : readyAt[i]) - Now);

        // --- Đường bay ---
        public float total, lat;       // quãng đường tính từ vạch xuất phát (âm là còn ở vạch chờ), độ lệch phải
        public float heading, move;    // hướng mũi và hướng bay thật, khi drift thì lệch nhau
        public float speed, yawRate, camYaw;
        public bool Drifting { get; private set; }
        public float Slip => Mathf.DeltaAngle(move, heading);
        int driftDir; float driftTime;

        // --- Tăng tốc và đạo cụ ---
        public float phaseEnd;
        public float gauge; public int nitros;
        public readonly RaceItem[] items = new RaceItem[2];
        float nitroUntil, miniUntil, miniWindow, padUntil, startUntil, shieldUntil, spinUntil, ufoUntil, magnetUntil, dragUntil, inkUntil, safeUntil, cloakUntil, skillSafeUntil, scrapeAt, wrongFor;
        float spinAngle, hop;

        // --- Kết quả ---
        public float finish;           // 0: chưa về đích
        public int rank = 1;
        public bool Finished => finish > 0;
        public int Lap => Mathf.Clamp(Mathf.FloorToInt(total / Track.Length) + 1, 1, RaceManager.Laps);

        static float Now => Time.time;
        static RaceTrack Track => RaceManager.I.Track;
        public bool Nitro => Now < nitroUntil;
        public bool Mini => Now < miniUntil || Now < startUntil;
        public bool OnPad => Now < padUntil;
        public bool Shielded => Now < shieldUntil;
        public bool Spinning => Now < spinUntil;
        public bool Ufo => Now < ufoUntil;
        public bool Inked => Now < inkUntil;
        public bool Magnet => Now < magnetUntil;
        public bool Cloaked => Now < cloakUntil;
        public bool Boosted => Nitro || Mini || OnPad || Magnet;
        public bool MiniReady => !Drifting && Now < miniWindow;
        public bool WrongWay => wrongFor > .8f;
        public float NitroLeft => Mathf.Clamp01((nitroUntil - Now) / NitroTime);
        public Vector3 Pos => plane.transform.position;

        public Racer(PlaneController p, int slot)
        {
            plane = p; this.slot = slot; var d = p.data;
            // Kéo chỉ số không chiến về khoảng hẹp để máy bay nào cũng đua được. Chiếc nặng thì nạp N2O nhanh hơn.
            top = Mathf.Lerp(77, 80.8f, Mathf.InverseLerp(36, 58, d.speed)); turn = Mathf.Lerp(47, 55, Mathf.InverseLerp(70, 125, d.turn));
            charge = Mathf.Lerp(1.25f, 1, (Mathf.InverseLerp(36, 58, d.speed) + Mathf.InverseLerp(70, 125, d.turn)) / 2);
        }

        /// Ba chỉ số khi đua, đưa về 0..1 để hiện ở màn chọn.
        public static (float top, float turn, float charge) StatsOf(PlaneData d)
        {
            float a = Mathf.InverseLerp(36, 58, d.speed), b = Mathf.InverseLerp(70, 125, d.turn); return (a, b, 1 - (a + b) / 2);
        }

        public void PlaceOnGrid(int cell)
        {
            total = -16 - cell / 2 * 15 - cell % 2 * 6; lat = cell % 2 == 0 ? -9 : 9;
            heading = move = camYaw = Track.Yaw(total); Sync();
        }

        // ---------------- Bay ----------------
        public void Step(float dt, bool go)
        {
            if (local) { if (go) Fly(dt); } else Follow(dt);
            // Bị trúng đòn thì xoay tròn và nảy lên.
            if (Spinning) { spinAngle += 620 * dt; hop = Mathf.Lerp(hop, 3.5f, 1 - Mathf.Exp(-6 * dt)); }
            else { spinAngle = Mathf.MoveTowards(Mathf.Repeat(spinAngle, 360), spinAngle % 360 > 180 ? 360 : 0, 700 * dt); if (spinAngle >= 360) spinAngle = 0; hop = Mathf.Lerp(hop, 0, 1 - Mathf.Exp(-5 * dt)); }
            camYaw = Mathf.LerpAngle(move, heading, .35f);
            Sync();
            gasDown = use = swap = reset = skill[0] = skill[1] = skill[2] = skill[3] = false;
        }

        void Fly(float dt)
        {
            bool control = !Spinning;
            float s = control ? Mathf.Clamp(steer, -1, 1) : 0, best = Limit();

            // Drift
            if (!Drifting && control && drift && Mathf.Abs(s) > .25f && speed > top * .5f) { Drifting = true; driftDir = s > 0 ? 1 : -1; driftTime = 0; }
            if (Drifting && (!drift || !control || speed < top * .35f)) EndDrift();
            // Nhận cả lúc nhả drift và bấm W/Space trong cùng khung hình.
            if (control && gasDown && MiniReady)
            {
                use = false; // Ưu tiên nhịp miễn phí, giữ lại bình N2O hoặc đạo cụ.
                miniUntil = Now + MiniTime;
                miniWindow = 0;
                speed += 6;
                RaceManager.I.Boosted(this, false);
            }
            float rate = Drifting ? driftDir * Mathf.Lerp(30, 118, (s * driftDir + 1) / 2) : s * turn * Mathf.Lerp(1.5f, 1, speed / top);
            if (Now < tangledUntil) rate *= .65f;
            yawRate = Mathf.Lerp(yawRate, rate, 1 - Mathf.Exp(-(Drifting ? 7 : 9) * dt));
            heading = Mathf.Repeat(heading + yawRate * dt, 360);
            if (Drifting)
            {
                driftTime += dt;
                float slip = Mathf.Abs(Slip);
                if (slip > 78) heading = Mathf.MoveTowardsAngle(heading, move, slip - 78);
                move = Mathf.LerpAngle(move, heading, 1 - Mathf.Exp(-2.1f * dt));
                speed -= speed * .16f * Mathf.InverseLerp(10, 70, slip) * dt;
                Charge(Mathf.InverseLerp(4, 40, slip) * .46f * charge * dt);
            }
            else move = Mathf.LerpAngle(move, heading, 1 - Mathf.Exp(-7 * dt));

            float want = !control ? top * .12f : brake ? top * .25f : gas || Boosted ? best : top * .3f;
            float accel = speed < want ? (Boosted ? 85 : Mathf.Lerp(48, 16, speed / best)) : !control ? 95 : brake ? 80 : gas ? 26 : 18;
            speed = Mathf.MoveTowards(speed, want, accel * dt);

            if (control && use) RaceManager.I.Use(this);
            for (int i = 0; i < 4; i++) if (control && skill[i]) RaceManager.I.UseSkill(this, i);
            if (swap && items[1] != RaceItem.None) (items[0], items[1]) = (items[1], items[0]);
            if (reset) { heading = move = Track.Yaw(total); lat = 0; speed = Mathf.Min(speed, 20); EndDrift(); miniWindow = 0; }

            var p = Track.Point(total, lat) + Quaternion.Euler(0, move, 0) * Vector3.forward * (speed * dt);
            float before = total;
            Track.Project(p, ref total, out lat);
            float offset = Mathf.MoveTowards(0, lateral, dt * 48);
            lat += offset; lateral -= offset;
            Walls();
            wrongFor = Mathf.Abs(Mathf.DeltaAngle(move, Track.Yaw(total))) > 100 && speed > 8 ? wrongFor + dt : 0;

            foreach (var pad in Track.Pads)
            {
                float d = Mathf.Repeat(total - pad, Track.Length);
                if (d < RaceTrack.PadLength && Mathf.Abs(lat - Track.PadLat(pad)) < RaceTrack.PadHalf + 1.5f) { if (!OnPad) RaceManager.I.Boosted(this, false); padUntil = Now + .9f; }
            }
            if (!Finished && total >= RaceManager.Laps * Track.Length)
            {
                // Nội suy đúng thời điểm chạm vạch để phân thắng bại chính xác hơn một khung hình.
                float over = Mathf.Clamp01((total - RaceManager.Laps * Track.Length) / Mathf.Max(.01f, total - before));
                finish = RaceManager.I.Clock - over * dt; bot = true; nitros = 0; items[0] = items[1] = RaceItem.None;
            }
        }

        float Limit()
        {
            float k = Nitro ? 1.38f : Magnet ? 1.3f : OnPad ? 1.26f : Mini ? 1.2f : 1;
            if (Cloaked) k *= 1.06f;
            if (Ufo) k *= .5f;
            if (Now < dragUntil) k *= .8f;
            if (Now < corridorUntil) k *= 1.3f;
            else if (Now < wellUntil) k *= .7f;
            return top * k * RaceManager.I.Pace(this);
        }

        void EndDrift()
        {
            if (Drifting && driftTime > .4f) miniWindow = Now + .7f;
            Drifting = false;
        }

        void Charge(float v)
        {
            if (RaceManager.Items) return;     // đua đạo cụ: N2O lấy từ hộp
            gauge += v;
            if (gauge < 1) return;
            if (nitros < MaxNitro) { nitros++; gauge -= 1; if (plane.IsPlayer) Sfx.PlayUI("Full"); } else gauge = 1;
        }

        void Walls()
        {
            float lim = RaceTrack.Half - 3.4f;
            if (Mathf.Abs(lat) <= lim) return;
            float side = Mathf.Sign(lat), along = Track.Yaw(total); lat = side * lim;
            float a = Mathf.DeltaAngle(along, move);
            bool back = Mathf.Abs(a) > 90; if (back) { along += 180; a = Mathf.DeltaAngle(along, move); }
            float into = a * side * (back ? -1 : 1);
            if (into <= 0) return;
            float hit = Mathf.Sin(into * Mathf.Deg2Rad);
            // Quệt nhẹ thì trượt theo vách, đâm thẳng thì mất nhiều tốc độ.
            if(Now<phaseEnd){heading=move=along;return;}
            if (Now > scrapeAt) { speed *= 1 - hit * .75f; scrapeAt = Now + .35f; Fx.Spark(Pos + RaceTrack.RightOf(Track.Forward(total)) * (side * 3), new Color(1, .7f, .3f), 8, 8); if (hit > .3f) { Sfx.Play("Crash", Pos, .5f); if (plane.IsPlayer) CameraRig.Shake(hit * .4f); } }
            else if (Random.value < .3f) Fx.Spark(Pos + RaceTrack.RightOf(Track.Forward(total)) * (side * 3), new Color(1, .7f, .3f), 1, 6);
            speed = Mathf.Max(speed - speed * .25f * Time.deltaTime, 0);
            move = along - side * (back ? -1 : 1) * 2;
            heading = Mathf.LerpAngle(heading, move, .35f);
            if (hit > .35f) { EndDrift(); miniWindow = 0; }
        }

        /// Hai máy bay chạm nhau: mỗi máy tự đẩy chiếc của mình ra.
        public void Bump(Racer o, float dt)
        {
            if(Now<phaseEnd || Now<o.phaseEnd)return;
            float ds = total - o.total, dl = lat - o.lat;
            ds = Mathf.Repeat(ds + Track.Length / 2, Track.Length) - Track.Length / 2;
            if (Mathf.Abs(ds) > 6 || Mathf.Abs(dl) > 6) return;
            float dir = dl != 0 ? Mathf.Sign(dl) : slot < o.slot ? -1 : 1;
            lat = Mathf.Clamp(lat + dir * (6 - Mathf.Abs(dl)) * 5 * dt, -RaceTrack.Half + 3.4f, RaceTrack.Half - 3.4f);
        }

        void Sync()
        {
            var p = Track.Point(total, lat, hop + (Ufo ? -1 : 0));
            float along = Mathf.Cos(Mathf.DeltaAngle(Track.Yaw(total), heading) * Mathf.Deg2Rad);
            plane.RacePose(p, heading, Track.Slope(total) * along, spinAngle);
        }

        // ---------------- Tăng tốc, trúng đòn ----------------
        public void StartNitro(float time = NitroTime) { nitroUntil = Now + time; speed += 8; RaceManager.I.Boosted(this, true); }
        public void StartBoost() { startUntil = Now + 1.3f; speed = top * .75f; RaceManager.I.Boosted(this, true); }
        public void StartShield() => shieldUntil = Now + 3;
        public void StartMagnet() => magnetUntil = Now + 2.2f;
        // Kỹ năng riêng của máy bay
        public void StartMini(float time) { miniUntil = Mathf.Max(miniUntil, Now + time); speed += 6; RaceManager.I.Boosted(this, false); }
        public void StartCloak(float time) => cloakUntil = Now + time;
        public void Guard(float time) => shieldUntil = Mathf.Max(shieldUntil, Now + time);
        public void Dodge(float time) => safeUntil = Mathf.Max(safeUntil, Now + time);
        public void Cleanse() => wellUntil = dragUntil = ufoUntil = inkUntil = 0;
        /// Bị nhiễu: mất tàng hình, tắt tăng tốc và bay chậm lại. Trả về false nếu đỡ được.
        public bool Jam(float time)
        {
            if (Now < corridorUntil || Shielded || Now < safeUntil || Now < skillSafeUntil) return false;
            cloakUntil = nitroUntil = miniUntil = startUntil = 0; dragUntil = Now + time; skillSafeUntil = Now + SkillRest; return true;
        }
        /// Trúng kỹ năng của đối thủ. Sau đó được miễn kỹ năng một lúc để không bị đánh dồn.
        public bool SkillSpin(float time)
        {
            if (Now < skillSafeUntil || !Spin(time)) return false;
            cloakUntil = 0; skillSafeUntil = Now + time + SkillRest; return true;
        }
        const float SkillRest = 6;
        public void Drag() { if (Now >= corridorUntil) dragUntil = Now + 2.2f; }
        public void Ink() => inkUntil = Now + 5;
        public void Abduct() { if (Now >= corridorUntil) ufoUntil = Now + 5; }

        /// Trả về false nếu khiên đỡ được.
        public bool Spin(float time)
        {
            if (Shielded || Now < safeUntil) return false;
            spinUntil = Now + time; safeUntil = Now + time + 1.2f; nitroUntil = miniUntil = padUntil = startUntil = magnetUntil = 0; Drifting = false; miniWindow = 0;
            if (plane.IsPlayer) CameraRig.Shake(.6f);
            return true;
        }

        public bool Give(RaceItem it)
        {
            for (int i = 0; i < 2; i++) if (items[i] == RaceItem.None) { items[i] = it; return true; }
            return false;
        }
        public void PopItem() { items[0] = items[1]; items[1] = RaceItem.None; }

        // ---------------- Mạng ----------------
        float netRaw, netFinish, netTotal, netLat, netHeading, netMove, netAt; bool netSeen;

        public void Write(BinaryWriter w)
        {
            w.Write(total); w.Half(lat); w.Half(heading); w.Half(move); w.Half(speed); w.Half(yawRate); w.Write(finish);
            int f = (Drifting ? 1 : 0) | (Nitro ? 2 : 0) | (Mini ? 4 : 0) | (OnPad ? 8 : 0) | (Shielded ? 16 : 0) | (Spinning ? 32 : 0) | (Ufo ? 64 : 0) | (Inked ? 128 : 0) | (Magnet ? 256 : 0) | (Cloaked ? 512 : 0);
            w.Write((ushort)f);
        }

        public void Read(BinaryReader r)
        {
            float t = r.ReadSingle(), l = r.Half(), h = r.Half(), m = r.Half(), v = r.Half(), y = r.Half(), fin = r.ReadSingle(); int f = r.ReadUInt16(); netRaw = t; netFinish = fin;
            if (local || !float.IsFinite(t) || !float.IsFinite(fin)) return;
            netTotal = Mathf.Clamp(t, -200, (RaceManager.Laps + 3) * Track.Length); netLat = Mathf.Clamp(l, -RaceTrack.Half, RaceTrack.Half); netHeading = h; netMove = m; netAt = Now;
            speed = Mathf.Clamp(v, 0, 200); yawRate = Mathf.Clamp(y, -200, 200); if (fin > 0) finish = fin;
            Drifting = (f & 1) != 0;
            float Hold(int bit) => (f & bit) != 0 ? Now + .3f : 0;
            nitroUntil = Hold(2); miniUntil = Hold(4); padUntil = Hold(8); shieldUntil = Hold(16); spinUntil = Hold(32); ufoUntil = Hold(64); inkUntil = Hold(128); magnetUntil = Hold(256); cloakUntil = Hold(512);
            if (!netSeen) { netSeen = true; total = netTotal; lat = netLat; heading = h; move = m; }
        }

        void Follow(float dt)
        {
            if (!netSeen) return;
            float age = Mathf.Min(Now - netAt, .35f), dev = Mathf.DeltaAngle(Track.Yaw(netTotal), netMove) * Mathf.Deg2Rad, k = 1 - Mathf.Exp(-10 * dt);
            float goal = netTotal + speed * Mathf.Cos(dev) * age, side = Mathf.Clamp(netLat + speed * Mathf.Sin(dev) * age, -RaceTrack.Half + 3.4f, RaceTrack.Half - 3.4f);
            if (Now - netAt < .35f) total += speed * Mathf.Cos(dev) * dt;
            total = Mathf.Abs(goal - total) > 60 ? goal : Mathf.Lerp(total, goal, k); lat = Mathf.Lerp(lat, side, k);
            heading = Mathf.LerpAngle(heading, netHeading + yawRate * age, k); move = Mathf.LerpAngle(move, netMove, k);
        }

        /// Chốt theo số liệu của chủ phòng.
        public void Settle() { if (!float.IsFinite(netRaw + netFinish)) return; total = netRaw; finish = netFinish; }

        /// Người chơi rời phòng: máy chủ lái tiếp.
        public void TakeOver() { local = bot = true; }
        /// Người chơi quay lại: theo gói tin của họ như trước.
        public void GiveBack() { local = bot = false; finish = 0; steer = 0; netSeen = false; netAt = -9; }
    }
}
