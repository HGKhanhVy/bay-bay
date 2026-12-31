using System.IO;
using UnityEditor;
using UnityEngine;

namespace BayBay.EditorTools
{
    // Bake portraits onto the shared inventory frame once, outside the player.
    public static class ShardSprites
    {
        const string Root = "Assets/_Game/";
        const string Output = Root + "Resources/Workshop/Shards/";
        const int Size = 256;

        static Texture2D Read(string file)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(File.ReadAllBytes(Root + file)))
                throw new System.IO.InvalidDataException(file);
            return tex;
        }

        [MenuItem("BayBay/Art/Bake aircraft shards")]
        public static void Bake()
        {
            var catalog = JsonUtility.FromJson<AircraftCatalogFileDTO>(
                File.ReadAllText(Root + "Resources/Data/aircrafts_catalog.json"));
            Directory.CreateDirectory(Output);
            var frame = Read("Editor/ShardFrame.png");
            try
            {
                foreach (var plane in catalog.aircrafts)
                {
                    var accent = plane.rarity switch
                    {
                        "SSR" => new Color(.78f,.38f,1f),
                        "S" => new Color(1f,.75f,.16f),
                        _ => new Color(.20f,.82f,1f)
                    };
                    var art = Read("Icons/" + plane.id + ".png");
                    var sprite = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
                    try
                    {
                        var pixels = new Color32[Size * Size];
                        for (int y=0; y<Size; y++)
                        for (int x=0; x<Size; x++)
                        {
                            float u=(x+.5f)/Size, v=(y+.5f)/Size;
                            var metal = frame.GetPixelBilinear(u,v);
                            float light = metal.grayscale;
                            var tint = Color.Lerp(accent,Color.white,Mathf.SmoothStep(0,.84f,Mathf.InverseLerp(.84f,1,light)));
                            var color = tint * (light * 1.28f);
                            float halo = Mathf.Clamp01(1f-Vector2.Distance(new Vector2(u,v),new Vector2(.49f,.46f))*2.8f);
                            color += accent * (.07f + .36f*halo*halo);
                            color.b += .06f;
                            color.a = metal.a;

                            // Keep the portrait clear of both puzzle cutouts.
                            float px=(u-.49f)/.625f+.5f;
                            float py=(v-.46f)/.625f*art.width/art.height+.5f;
                            if (px>=0 && px<=1 && py>=0 && py<=1)
                            {
                                var ink = art.GetPixelBilinear(px,py);
                                color = Color.Lerp(color, ink*1.17f, ink.a);
                                color.a = metal.a;
                            }
                            pixels[y*Size+x] = color;
                        }
                        sprite.SetPixels32(pixels);
                        File.WriteAllBytes(Output + plane.id + ".png", sprite.EncodeToPNG());
                    }
                    finally
                    {
                        Object.DestroyImmediate(sprite);
                        Object.DestroyImmediate(art);
                    }
                }
            }
            finally { Object.DestroyImmediate(frame); }
            AssetDatabase.Refresh();
            foreach (var plane in catalog.aircrafts)
            {
                var path = Output + plane.id + ".png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            Debug.Log("Baked aircraft shards: " + catalog.aircrafts.Length);
        }
    }
}
