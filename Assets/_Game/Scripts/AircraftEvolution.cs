using UnityEngine;

namespace BayBay
{
    // Only visual geometry changes. The original prefab retains its physics, stats and controller.
    public static class AircraftEvolution
    {
        public static int MaxStage(string id) => id switch
        {
            "PhantomX" or "Seraph" or "Inferno" => 5,
            "XichUng" or "SaoBang" or "ThietGiap" or "Mirage" => 4,
            _ => 1
        };

        public static bool Supports(string id) => MaxStage(id) > 1;

        // Degrees of travel for the stock wing pivots retained by promoted hulls.
        public static int Sweep(string id, int stage) => Stage(id, stage) == 1 ? 0 : id switch
        {
            "XichUng" when stage == 2 => 23,
            "SaoBang" => stage == 2 ? 22 : 10,
            "ThietGiap" => 8,
            _ => 0
        };

        public static int Stage(string id, int star) => star >= 2 && star <= MaxStage(id) ? star : 1;

        public static int Owned(string id)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (AutoTest.PreviewForm > 0 && !AuthClient.LoggedIn && !NetGame.Online)
                return Stage(id, AutoTest.PreviewForm);
#endif
            if (!Supports(id) || !AuthClient.LoggedIn) return 1;
            var record = System.Array.Find(AuthClient.OwnedAircrafts, a => a != null && a.aircraftId == id);
            return Stage(id, record?.star ?? 1);
        }

        public static bool Apply(Transform visual, string id, int star)
        {
            int stage = Stage(id, star);
            if (stage == 1) return false;
            var old = visual.Find("Model");
            var source = Resources.Load<GameObject>($"Evolution/{id}_T{stage}");
            if (!old || !source)
            {
                Debug.LogWarning($"Missing evolution model for {id} T{stage}. Keeping original.");
                return false;
            }
            var next = Object.Instantiate(source, visual, false).transform;
            next.name = "Model";
            next.SetLocalPositionAndRotation(old.localPosition, old.localRotation);
            next.localScale = old.localScale;
            // Remove old markers from hierarchy immediately, including inactive preview searches.
            old.gameObject.SetActive(false);
            old.SetParent(null, false);
            if (Application.isPlaying) Object.Destroy(old.gameObject);
            else Object.DestroyImmediate(old.gameObject);
            return true;
        }
    }
}
