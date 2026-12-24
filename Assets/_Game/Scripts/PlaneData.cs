using UnityEngine;

namespace BayBay
{
    /// Chỉ số của một loại máy bay. Chỉnh trong Assets/_Game/Data.
    [CreateAssetMenu(menuName = "BayBay/Plane")]
    public class PlaneData : ScriptableObject
    {
        public string title, role;
        [TextArea] public string description;
        public GameObject prefab;
        public Sprite icon;
        [Header("Chỉ số")]
        public float maxHp = 1000;
        [Tooltip("Tốc độ bay thường (đơn vị/giây)")] public float speed = 45;
        [Tooltip("Tốc độ quay đầu (độ/giây)")] public float turn = 95;
        [Header("Súng chính")]
        public float damage = 60;
        public float fireInterval = .3f;
        public float bulletSpeed = 240;
        public float range = 240;
        [Tooltip("Bật: các nòng bắn luân phiên. Tắt: bắn cùng lúc.")] public bool alternateMuzzles = true;
        [Header("Cánh khi tăng tốc")]
        [Tooltip("Góc cụp cánh về sau")] public float wingFold = 24;
        [Tooltip("Góc nghiêng quạt về trước (máy bay quạt ống)")] public float wingTilt;
        [Header("Kỹ năng")]
        public SkillData skill1 = new();
        public SkillData skill2 = new();
    }
}
