using UnityEditor;
using UnityEngine;

namespace GameTrial.Editor
{
    /// <summary>
    /// Optional material conversion for imported VRM/FBX characters.
    /// Prefers lilToon when that shader is present, otherwise ResortToonLit.
    /// </summary>
    public static class VrmMaterialUtility
    {
        public static int ConvertHierarchy(GameObject root, bool preferLilToon)
        {
            if (root == null)
            {
                return 0;
            }

            Shader target = ResolveTargetShader(preferLilToon);
            if (target == null)
            {
                Debug.LogWarning("No lilToon or ResortToonLit shader was found. Materials were left unchanged.");
                return 0;
            }

            int converted = 0;
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                converted += ConvertRenderer(renderers[i], target);
            }

            return converted;
        }

        static int ConvertRenderer(Renderer renderer, Shader target)
        {
            if (renderer == null)
            {
                return 0;
            }

            Material[] shared = renderer.sharedMaterials;
            int converted = 0;
            for (int i = 0; i < shared.Length; i++)
            {
                Material source = shared[i];
                if (source == null)
                {
                    continue;
                }

                Material clone = new Material(source);
                Color color = ReadColor(clone);
                Texture mainTex = ReadMainTex(clone);
                clone.shader = target;
                WriteColor(clone, color);
                WriteMainTex(clone, mainTex);
                shared[i] = clone;
                converted++;
            }

            renderer.sharedMaterials = shared;
            return converted;
        }

        static Shader ResolveTargetShader(bool preferLilToon)
        {
            if (preferLilToon)
            {
                Shader lil = Shader.Find("lilToon");
                if (lil != null)
                {
                    return lil;
                }
            }

            Shader resort = Shader.Find("GameTrial/ResortToonLit");
            if (resort != null)
            {
                return resort;
            }

            return Shader.Find("Universal Render Pipeline/Lit");
        }

        static Color ReadColor(Material material)
        {
            if (material.HasProperty("_BaseColor"))
            {
                return material.GetColor("_BaseColor");
            }

            if (material.HasProperty("_Color"))
            {
                return material.GetColor("_Color");
            }

            return Color.white;
        }

        static Texture ReadMainTex(Material material)
        {
            if (material.HasProperty("_BaseMap"))
            {
                return material.GetTexture("_BaseMap");
            }

            if (material.HasProperty("_MainTex"))
            {
                return material.GetTexture("_MainTex");
            }

            return null;
        }

        static void WriteColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
        }

        static void WriteMainTex(Material material, Texture texture)
        {
            if (texture == null)
            {
                return;
            }

            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", texture);
            }

            if (material.HasProperty("_MainTex"))
            {
                material.SetTexture("_MainTex", texture);
            }
        }
    }
}
