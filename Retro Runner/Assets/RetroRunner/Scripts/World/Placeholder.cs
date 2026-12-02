using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RetroRunner.World
{
    /// <summary>
    /// Peças provisórias (cubos e cilindros coloridos) até a arte definitiva chegar.
    /// Materiais são reaproveitados por cor para manter poucos draw calls.
    /// </summary>
    public static class Placeholder
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        // A chave é a Color em float (não Color32) para não confundir intensidades acima de 1.
        static readonly Dictionary<(Color, bool), Material> Cache = new Dictionary<(Color, bool), Material>();
        static Material litBase;
        static Shader unlitShader;

        /// <summary>Material com iluminação (URP Lit), fosco.</summary>
        public static Material Lit(Color color) => Get(color, glow: false);

        /// <summary>
        /// Material sem iluminação para neon e luzes. Cores acima de 1 brilham com o Bloom.
        /// </summary>
        public static Material Glow(Color color, float intensity = 2f) => Get(color * intensity, glow: true);

        public static Transform Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool castShadows = false)
            => Create(PrimitiveType.Cube, name, parent, position, scale, material, castShadows);

        public static Transform Cylinder(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool castShadows = false)
            => Create(PrimitiveType.Cylinder, name, parent, position, scale, material, castShadows);

        public static void SetMaterial(Transform target, Material material)
        {
            target.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        static Transform Create(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool castShadows)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());

            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localScale = scale;

            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return t;
        }

        static Material Get(Color color, bool glow)
        {
            var key = (color, glow);
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Material material;
            if (glow && UnlitShader() != null)
            {
                material = new Material(UnlitShader());
            }
            else
            {
                material = new Material(LitBase());
                if (material.HasProperty(SmoothnessId))
                    material.SetFloat(SmoothnessId, 0.15f);
            }

            material.name = $"Placeholder {(glow ? "Glow" : "Lit")} {ColorUtility.ToHtmlStringRGB(color)}";
            if (material.HasProperty(BaseColorId))
                material.SetColor(BaseColorId, color);
            else
                material.color = color;

            Cache[key] = material;
            return material;
        }

        static Material LitBase()
        {
            if (litBase == null)
            {
                // O material padrão dos primitivos é o do render pipeline ativo (URP Lit),
                // que sempre vai para o build.
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                litBase = probe.GetComponent<MeshRenderer>().sharedMaterial;
                Object.Destroy(probe);
            }

            return litBase;
        }

        static Shader UnlitShader()
        {
            if (unlitShader == null)
                unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            return unlitShader;
        }
    }
}
