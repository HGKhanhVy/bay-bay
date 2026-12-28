using System;
using UnityEngine;

namespace BayBay
{
    [Serializable]
    public class AircraftSkillDTO
    {
        public string slot;
        public int id;
        public string idName;
        public string title;
        public string description;
        public float cooldown;
    }

    [Serializable]
    public class AircraftGrowthDTO
    {
        public float hpPerLevel;
        public float damagePerLevel;
        public float starMultiplier;
    }

    [Serializable]
    public class AircraftRoleDTO
    {
        public int id, sortOrder;
        public string code, name, description, color, icon;
        public bool active;
        public Color Accent => ColorUtility.TryParseHtmlString(color, out var tint) ? tint : Color.white;
    }

    [Serializable]
    public class AircraftCatalogItemDTO
    {
        public int roleId;
        public string id;
        public string title;
        public int rank;
        public string rarity;
        public bool isLimited;
        public string[] poolTags;
        public string role;
        public string airRole;
        public string grade;
        public string description;
        public string passive;
        public string trait;
        public float maxHp;
        public float speed;
        public float turn;
        public float damage;
        public float fireInterval;
        public float bulletSpeed;
        public float range;
        public bool alternateMuzzles;
        public int salvos;
        public AircraftSkillDTO[] skills;
        public AircraftGrowthDTO growth;
        public int configVersion;
    }

    [Serializable]
    public class AircraftCatalogFileDTO
    {
        public int configVersion;
        public AircraftCatalogItemDTO[] aircrafts;
        public AircraftRoleDTO[] aircraftRoles;
    }

    /// Đồng bộ thông số & kỹ năng chiến cơ 2 chiều:
    /// - Offline / Luyện tập: đọc từ Resources/Data/aircrafts_catalog.json.
    /// - Online (đăng nhập): áp dữ liệu sống từ MongoDB (/api/bootstrap hoặc /api/aircrafts).
    public static class AircraftCatalogSync
    {
        public static AircraftRoleDTO[] Roles { get; private set; } = Array.Empty<AircraftRoleDTO>();
        public static AircraftRoleDTO Role(int id) => Array.Find(Roles, r=>r.id==id);
        public static string RoleName(PlaneData p) => Role(p.roleId)?.name ?? p.role;

        static void SetRoles(AircraftRoleDTO[] roles)
        {
            if(roles==null || roles.Length==0)return;
            Roles=Array.FindAll(roles,r=>r!=null && r.id>0 && !string.IsNullOrEmpty(r.name));
            Array.Sort(Roles,(a,b)=>a.sortOrder!=b.sortOrder?a.sortOrder.CompareTo(b.sortOrder):a.id.CompareTo(b.id));
        }

        public static int ActiveVersion { get; private set; }
        public static string Source { get; private set; } = "asset";
        public static AircraftCatalogItemDTO[] ActiveItems { get; private set; } = Array.Empty<AircraftCatalogItemDTO>();

        public static void ApplyOffline(GameConfig cfg)
        {
            if (!cfg || cfg.planes == null) return;
            var ta = Resources.Load<TextAsset>("Data/aircrafts_catalog");
            if (!ta || string.IsNullOrEmpty(ta.text)) return;
            try
            {
                var file = JsonUtility.FromJson<AircraftCatalogFileDTO>(ta.text);
                if (file?.aircrafts == null || file.aircrafts.Length == 0) return;
                SetRoles(file.aircraftRoles);
                ApplyItems(cfg, file.aircrafts, file.configVersion, "offline-json");
            }
            catch (Exception e)
            {
                Debug.LogWarning("AircraftCatalogSync offline JSON error: " + e.Message);
            }
        }

        public static void ApplyOnline(GameConfig cfg, AircraftCatalogItemDTO[] items, int version, AircraftRoleDTO[] roles)
        {
            if (!cfg || cfg.planes == null || items == null || items.Length == 0) return;
            SetRoles(roles);
            ApplyItems(cfg, items, version, "api");
        }

        static void ApplyItems(GameConfig cfg, AircraftCatalogItemDTO[] items, int version, string src)
        {
            ActiveItems = items;
            ActiveVersion = version;
            Source = src;

            foreach (var it in items)
            {
                if (it == null || string.IsNullOrEmpty(it.id)) continue;
                var pd = FindPlane(cfg.planes, it.id);
                if (!pd) continue;

                if (Role(it.roleId)!=null) pd.roleId=it.roleId;
                if (!string.IsNullOrEmpty(it.title)) pd.title = it.title;
                if (!string.IsNullOrEmpty(it.role)) pd.role = it.role;
                if (!string.IsNullOrEmpty(it.description)) pd.description = it.description;
                if (it.passive != null) pd.passive = it.passive;
                if (it.trait != null) pd.trait = it.trait;
                if (it.maxHp > 0) pd.maxHp = it.maxHp;
                if (it.speed > 0) pd.speed = it.speed;
                if (it.turn > 0) pd.turn = it.turn;
                if (it.damage > 0) pd.damage = it.damage;
                if (it.fireInterval > 0) pd.fireInterval = it.fireInterval;
                if (it.bulletSpeed > 0) pd.bulletSpeed = it.bulletSpeed;
                if (it.range > 0) pd.range = it.range;
                pd.alternateMuzzles = it.alternateMuzzles;
                if (it.salvos > 0) pd.salvos = it.salvos;
                if (Enum.TryParse<AirRole>(it.airRole, out var ar)) pd.airRole = ar;
                if (Enum.TryParse<AirGrade>(it.grade, out var ag)) pd.grade = ag;

                if (it.skills != null)
                {
                    foreach (var sk in it.skills)
                    {
                        if (sk == null) continue;
                        var target = sk.slot switch
                        {
                            "skill1" => pd.skill1,
                            "skill2" => pd.skill2,
                            "maneuver" => pd.maneuver,
                            "ultimate" => pd.ultimate,
                            _ => null
                        };
                        if (target == null) continue;
                        if (Enum.IsDefined(typeof(SkillId), sk.id)) target.id = (SkillId)sk.id;
                        if (!string.IsNullOrEmpty(sk.title)) target.title = sk.title;
                        if (sk.description != null) target.description = sk.description;
                        if (sk.cooldown > 0) target.cooldown = sk.cooldown;
                    }
                }
            }
            Debug.Log($"AircraftCatalogSync applied {items.Length} aircrafts (v{version}, source={src})");
        }

        static PlaneData FindPlane(PlaneData[] planes, string id)
        {
            foreach (var p in planes)
                if (p && string.Equals(p.name, id, StringComparison.OrdinalIgnoreCase)) return p;
            return null;
        }
    }
}
