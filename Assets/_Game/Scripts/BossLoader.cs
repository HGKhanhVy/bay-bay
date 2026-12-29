using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace BayBay
{
    /// Tải một boss theo yêu cầu. Dùng chung cho bộ sưu tập và trận Viễn chinh; gọi Dispose để trả bộ nhớ.
    public sealed class BossLoader
    {
        public GameObject Source { get; private set; }
        public Material Skin { get; private set; }
        public bool Ok => Source && Skin;
        AssetBundle bundle; UnityWebRequest request; bool dead;

        public IEnumerator Load(string id, Action<float> progress)
        {
#if UNITY_EDITOR
            Source = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Models/Boss/{id}_LOD0.fbx");
            Skin = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Game/Models/Boss/{id}_LOD0.mat");
            yield return null;
#else
            string file = Application.streamingAssetsPath + "/Bosses/" + id.ToLowerInvariant();
            // buildGUID đổi theo mỗi bản build, trình duyệt không dùng nhầm gói cũ
            string url = file.Contains("://") ? file + "?v=" + Application.buildGUID : new Uri(file).AbsoluteUri;
            request = UnityWebRequestAssetBundle.GetAssetBundle(url);
            var wait = request.SendWebRequest();
            while (!wait.isDone) { progress?.Invoke(request.downloadProgress); yield return null; if (dead) yield break; }
            if (request.result != UnityWebRequest.Result.Success) { Debug.LogWarning("Boss: " + request.error); request.Dispose(); request = null; yield break; }
            bundle = DownloadHandlerAssetBundle.GetContent(request); request.Dispose(); request = null;
            if (!bundle) yield break;
            var a = bundle.LoadAssetAsync<GameObject>("model"); yield return a; if (dead) yield break; Source = a.asset as GameObject;
            var b = bundle.LoadAssetAsync<Material>("skin"); yield return b; if (dead) yield break; Skin = b.asset as Material;
#endif
        }

        public void Dispose()
        {
            dead = true;
            if (request != null) { request.Abort(); request.Dispose(); request = null; }
            if (bundle) bundle.Unload(true);
            bundle = null; Source = null; Skin = null;
        }
    }
}
