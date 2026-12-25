using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AAOH.Presentation.Editor
{
    public static class SolsticeCourtBuilder
    {
        public const string Folder = "Assets/_AAOH/Art/Solstice";
        public const string PathName = Folder + "/SolsticeCourt.prefab";

        public static GameObject Build()
        {
            var model = Load<GameObject>(Folder + "/HighCourt.fbx");
            var shader = Load<Shader>(Folder + "/Solstice.shader");
            if (!AssetDatabase.IsValidFolder(Folder + "/Materials"))
                AssetDatabase.CreateFolder(Folder, "Materials");
            GameObject root = Object.Instantiate(model);
            try
            {
                root.name = "SolsticeCourt";
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    r.lightProbeUsage = LightProbeUsage.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                    var materials = r.sharedMaterials;
                    for (int i = 0; i < materials.Length; ++i)
                    {
                        var slot = materials[i].name.Replace("SC_", "");
                        if (r.name == "Penumbra") slot = "Contact";
                        if (r.name == "Sparks") slot = "Motes";
                        materials[i] = Resolve(shader, slot);
                    }
                    r.sharedMaterials = materials;
                }
                root.AddComponent<SolsticeCourt>().BindModules();
                return PrefabUtility.SaveAsPrefabAsset(root, PathName);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);

        private static Material Resolve(Shader shader, string slot)
        {
            string path = Folder + "/Materials/" + slot + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(shader) { name = slot };
            void Surface(int kind, string hex, bool transparent = false)
            {
                ColorUtility.TryParseHtmlString("#" + hex, out Color tint);
                m.SetColor("_Tint", tint);
                m.SetFloat("_Kind", kind);
                if (transparent)
                {
                    m.SetFloat("_Depth", 0);
                    m.renderQueue = (int)RenderQueue.Transparent - 2;
                }
            }
            void Texture(string file, float strength = 0, float metal = 0)
            {
                bool rock = file == "old_sandstone_02" || file == "monastery_stone_floor";
                string stem = rock ? Folder + "/" + file : AAOHMainMenuEnvironmentBuilder.TexturesFolder + "/Tex_Menu_" + file;
                m.SetTexture("_MainTex", Load<Texture2D>(stem + (rock ? "_Diffuse.jpg" : "_HD.png")));
                if (strength > 0)
                    m.SetTexture("_BumpMap", Load<Texture2D>(stem + (rock ? "_nor_gl.jpg" : "_Normal_HD.png")));
                m.SetFloat("_Bump", strength);
                m.SetFloat("_Metal", metal);
            }
            switch (slot)
            {
                case "Ashlar": Surface(0,"eadbe4"); Texture("old_sandstone_02",.93f); break;
                case "Pavement": Surface(0,"c1bdcd"); Texture("monastery_stone_floor",.82f); break;
                case "Slate": Surface(0,"495575"); Texture("AshlarMarble",.54f); break;
                case "Gold": Surface(0,"ffefd0"); Texture("HammeredGold",.36f,1); break;
                case "Bronze": Surface(0,"a1b5ca"); Texture("VerdigrisBronze",.48f,.49f); break;
                case "Dial": Texture("PlazaMosaic",.44f,.23f); break;
                case "Silk": Texture("SanctuaryBanner"); Surface(1,"ffffff"); break;
                case "Heaven": Texture("TwilightSky"); Surface(2,"ffffff"); break;
                case "Mist": Surface(3,"6b5776"); break;
                case "Keep": Surface(4,"403653"); break;
                case "Spire": Surface(4,"182143"); break;
                case "Letter": Surface(5,"ffe79b"); break;
                case "Shadow": Surface(6,"161023"); break;
                case "Halo": Surface(7,"ffffff",true); break;
                case "Contact": Surface(8,"ffffff",true); break;
                case "Motes": Surface(9,"ffe2a1"); break;
                case "Amber": Surface(10,"ffac39"); break;
                case "Aqua": Surface(10,"6ae7fc"); break;
                case "Lantern": Surface(10,"ffe298"); break;
                case "Swallow": Surface(12,"ffffff"); break;
                case "Fire": Surface(11,"ffffff",true); break;
                default: throw new InvalidDataException("Unknown court material " + slot);
            }
            AssetDatabase.CreateAsset(m,path);
            return m;
        }
    }
}
