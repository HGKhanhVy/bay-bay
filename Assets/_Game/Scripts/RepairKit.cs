using System.Collections.Generic;
using UnityEngine;

namespace BayBay
{
    public class RepairKit : MonoBehaviour
    {
        public static readonly List<RepairKit> All = new();
        public float healFraction = .4f, respawnSeconds = 20;
        public Transform visual;
        float readyAt;
        public bool Ready => Time.time >= readyAt;
        public void NetSet(bool ready) { if (ready != Ready) readyAt = ready ? 0 : float.MaxValue; }
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        void Update()
        {
            visual.gameObject.SetActive(Ready);
            if (!Ready) return;
            visual.localRotation = Quaternion.Euler(-20, Time.time * 90, 0);
            visual.localPosition = Vector3.up * (Mathf.Sin(Time.time * 3) * .8f);
            if (NetGame.IsClient) return;
            foreach (var p in PlaneController.Planes)
                if (p.Alive && p.Hp < p.maxHp - 1 && (p.Pos - transform.position).sqrMagnitude < 12 * 12)
                {
                    p.Heal(p.maxHp * healFraction);
                    Sfx.Play(Sfx.Heal, p.Pos, .6f);
                    readyAt = Time.time + respawnSeconds;
                    return;
                }
        }
    }
}
