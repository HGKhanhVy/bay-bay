using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace BayBay
{
    // Blender exporter stores flat-shaded triangles in X,Z,Y order, with a surface tag in alpha.
    internal abstract class TrialTerrain : MonoBehaviour
    {
        readonly List<Object> owned = new();
        protected Material terrain;
        Material oldSky;
        protected T Own<T>(T item) where T:Object { owned.Add(item); return item; }
        public bool Defense { get; protected set; }
        public string Message { get; protected set; }
        public bool Hazard { get; protected set; }

        public abstract void Load();
        public abstract void ToggleDefense();
        public abstract void ClearShot();
        public abstract void Tick(PlaneController player);
        protected abstract bool IsObstacle(string id);
        protected virtual void Register(string id,GameObject go,Mesh mesh,MeshCollider collider) {}

        protected void SetSky(string shader, string texture)
        {
            oldSky = RenderSettings.skybox;
            var sky = Own(new Material(Resources.Load<Shader>(shader)));
            sky.mainTexture = Resources.Load<Texture2D>(texture);
            RenderSettings.skybox = sky;
        }

        protected void ReadChunk(BinaryReader r)
        {
            string id=r.ReadString();
            int count=r.ReadInt32();
            var vertices=new Vector3[count];
            var colors=new Color32[count];
            var indices=new int[count];
            for(int j=0;j<count;j++)
            {
                vertices[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                colors[j]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                indices[j]=(j/3)*3+2-j%3;
            }
            var mesh=Own(new Mesh {name=id,indexFormat=count>65535?IndexFormat.UInt32:IndexFormat.UInt16});
            mesh.vertices=vertices; mesh.colors32=colors; mesh.triangles=indices;
            var go=new GameObject(id);
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=terrain;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            if (!IsObstacle(id)) return;
            go.layer=Damageable.ObstacleLayer;
            var collider=go.AddComponent<MeshCollider>();
            collider.sharedMesh=mesh;
            Register(id,go,mesh,collider);
        }

        protected void OnDestroy()
        {
            RenderSettings.skybox = oldSky;
            foreach (var resource in owned) if (resource) Destroy(resource);
        }
    }
}
