using System;
using UnityEngine;

namespace BayBay
{
    /// Âm thanh tạm, tổng hợp bằng code. Thay bằng AudioClip thật khi có.
    public static class Sfx
    {
        public static AudioClip Shoot, Heavy, Laser, Boom, Hit, Dash, Heal, Click, Win, Lose;
        static AudioSource src;
        const int Rate = 22050;

        public static void Init(GameObject host)
        {
            src = host.AddComponent<AudioSource>(); src.spatialBlend = 0; src.playOnAwake = false;
            if (Shoot) return;
            var rnd = new System.Random(3); float lp = 0;
            float Noise(float k) => lp += ((float)rnd.NextDouble() * 2 - 1 - lp) * k;
            float Sin(float ph) => Mathf.Sin(ph * Mathf.PI * 2);
            // Tần số quét f0->f1: pha là tích phân.
            float Sweep(float t, float d, float f0, float f1) => Sin(f0 * t + (f1 - f0) * t * t / (2 * d));
            Shoot = Make(.09f, t => (Sweep(t, .09f, 1100, 350) * .5f + Noise(.5f) * .4f) * (1 - t / .09f));
            Heavy = Make(.22f, t => (Sweep(t, .22f, 420, 70) * .7f + Noise(.3f) * .6f) * Mathf.Pow(1 - t / .22f, 2));
            Laser = Make(.45f, t => (Sweep(t, .45f, 1900, 120) * .5f + Sweep(t, .45f, 950, 60) * .4f) * Mathf.Pow(1 - t / .45f, 1.5f));
            Boom = Make(.7f, t => (Noise(.12f) * 2.2f + Sweep(t, .7f, 110, 35) * .6f) * Mathf.Pow(1 - t / .7f, 2.5f));
            Hit = Make(.05f, t => Noise(.8f) * (1 - t / .05f) * .7f);
            Dash = Make(.3f, t => Noise(.1f + t) * Mathf.Sin(t / .3f * Mathf.PI) * 1.2f);
            Heal = Make(.45f, t => Sin((t < .13f ? 523 : t < .26f ? 659 : 784) * t) * .4f * (1 - t / .45f));
            Click = Make(.05f, t => Sin(900 * t) * .4f * (1 - t / .05f));
            Win = Make(1.1f, t => Sin((t < .18f ? 523 : t < .36f ? 659 : t < .54f ? 784 : 1047) * t) * .45f * (1 - t / 1.1f));
            Lose = Make(1.1f, t => Sin((t < .3f ? 392 : t < .6f ? 330 : 262) * t) * .45f * (1 - t / 1.1f));
        }

        static AudioClip Make(float dur, Func<float, float> f)
        {
            var d = new float[(int)(dur * Rate)];
            for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(f(i / (float)Rate), -1, 1);
            var c = AudioClip.Create("sfx", d.Length, 1, Rate, false); c.SetData(d, 0);
            return c;
        }

        public static void Play(AudioClip c, Vector3 pos, float vol)
        {
            var p = MatchManager.I ? MatchManager.I.Player : null;
            if (p) vol *= Mathf.Clamp01(1.2f - Vector3.Distance(p.Pos, pos) / 210);
            if (vol > .02f) src.PlayOneShot(c, vol * .6f);
        }
        public static void PlayUI(AudioClip c) => src.PlayOneShot(c, .6f);
    }
}
