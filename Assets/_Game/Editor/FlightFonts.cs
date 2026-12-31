using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace BayBay.EditorTools
{
    // Bake glyphs on the workstation so WebGL never needs the OS font rasterizer.
    public static class FlightFonts
    {
        [MenuItem("BayBay/UI/Bake Vietnamese SDF")]
        public static void Bake()
        {
            ShaderUtilities.GetShaderPropertyIDs();
            var latin=Enumerable.Range(32,95).Concat(Enumerable.Range(160,96))
                .Concat(Enumerable.Range(0x1ea0,90)).Select(c=>(char)c);
            string glyphs=new string(latin.ToArray())+"ĂăĐđĨĩŨũƠơƯư–—•…›−";
            TMP_FontAsset fallback=null;
            foreach(string weight in new[]{"Symbols","Medium","Bold"})
            {
                bool symbols=weight=="Symbols";
                string name=symbols?"FlightSymbols":"BeVietnamPro-"+weight;
                int atlas=symbols?512:2048;
                var source=AssetDatabase.LoadAssetAtPath<Font>("Assets/_Game/Fonts/"+name+".ttf");
                string path="Assets/TextMesh Pro/Resources/"+name+".asset";
                var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                bool fresh=!font;
                if(fresh)font=TMP_FontAsset.CreateFontAsset(source,72,8,GlyphRenderMode.SDFAA,atlas,atlas,AtlasPopulationMode.Dynamic,false);
                else
                {
                    font.atlasPopulationMode=AtlasPopulationMode.Dynamic;
                    font.ClearFontAssetData();
                }
                font.name=name;
                font.TryAddCharacters(symbols?"→↓⏱▶▸◆◈★⚡✓✦⬡":glyphs,out string missing);
                if(!string.IsNullOrEmpty(missing))
                    throw new InvalidOperationException("Missing glyphs "+missing);
                font.atlasPopulationMode=AtlasPopulationMode.Static;
                if(symbols) fallback=font;
                else font.fallbackFontAssetTable=new System.Collections.Generic.List<TMP_FontAsset>{fallback};
                font.material.name=name+" SDF";
                font.atlasTexture.name=name+" Atlas";
                font.atlasTexture.filterMode=FilterMode.Bilinear;
                if(fresh)
                {
                    AssetDatabase.CreateAsset(font,path);
                    AssetDatabase.AddObjectToAsset(font.material,font);
                    AssetDatabase.AddObjectToAsset(font.atlasTexture,font);
                }
                EditorUtility.SetDirty(font);
                EditorUtility.SetDirty(font.material);
                EditorUtility.SetDirty(font.atlasTexture);
                if(weight=="Medium")
                {
                    TMP_Settings.defaultFontAsset=font;
                    EditorUtility.SetDirty(TMP_Settings.instance);
                }
                Debug.Log($"Flight SDF {name} chars={font.characterTable.Count} missing={missing}");
            }
            AssetDatabase.SaveAssets();
        }
    }
}
