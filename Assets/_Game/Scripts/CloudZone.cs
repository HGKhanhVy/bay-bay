using System.Collections.Generic;
using UnityEngine;

namespace BayBay
{
    /// Đám mây che máy bay (tương đương bụi cỏ).
    public class CloudZone : MonoBehaviour
    {
        static readonly List<CloudZone> all = new();
        public float radius = 20;
        Vector3 home;
        void Awake() => home = transform.position;
        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);
        void Update() => transform.position = home + Vector3.up * (Mathf.Sin(Time.time * .9f + home.x * .07f + home.z * .1f) * 1.2f);
        public static bool Contains(Vector3 p)
        {
            foreach (var c in all) if ((c.home - p).sqrMagnitude < c.radius * c.radius) return true;
            return false;
        }
    }
}
