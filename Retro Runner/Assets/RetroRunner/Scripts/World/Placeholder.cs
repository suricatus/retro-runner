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
        /// <summary>
        /// Materiais-modelo em Resources (URP Lit e URP Unlit). Precisam ser arquivos: num build,
        /// o material padrão dos primitivos é o antigo (Standard) e aparece rosa no URP, e um
        /// shader pedido só por nome (Shader.Find) não vai para o build.
        /// Criados pelo menu Retro Runner > Aplicar configurações do projeto.
        /// </summary>
        public const string LitMaterialPath = "Materials/PlaceholderLit";
        public const string UnlitMaterialPath = "Materials/PlaceholderUnlit";

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        enum Kind
        {
            Matte,
            Shiny,
            Glow,
        }

        // A chave é a Color em float (não Color32) para não confundir intensidades acima de 1.
        static readonly Dictionary<(Color, Kind), Material> Cache = new Dictionary<(Color, Kind), Material>();
        static Material litBase;
        static Shader unlitShader;

        /// <summary>Material com iluminação (URP Lit), fosco.</summary>
        public static Material Lit(Color color) => Get(color, Kind.Matte);

        /// <summary>Material com iluminação e brilho (água, cromado, vidro).</summary>
        public static Material Shiny(Color color) => Get(color, Kind.Shiny);

        /// <summary>
        /// Material sem iluminação para neon e luzes. Cores acima de 1 brilham com o Bloom.
        /// </summary>
        public static Material Glow(Color color, float intensity = 2f) => Get(WithAlpha(color * intensity), Kind.Glow);

        /// <summary>
        /// Material de luz só seu (fora do cache), para mudar de cor com <see cref="SetColor"/>.
        /// Quem cria destrói com Object.Destroy.
        /// </summary>
        public static Material CreateGlow(Color hdrColor)
        {
            var material = UnlitShader() != null ? new Material(UnlitShader()) : new Material(LitBase());
            material.name = "Placeholder Glow (próprio)";
            SetColor(material, hdrColor);
            return material;
        }

        public static void SetColor(Material material, Color color)
        {
            color.a = 1f;
            if (material.HasProperty(BaseColorId))
                material.SetColor(BaseColorId, color);
            else
                material.color = color;
        }

        /// <summary>Peça com uma malha qualquer (ex.: <see cref="LowPolyMeshes.Cone"/>).</summary>
        public static Transform MeshPart(string name, Transform parent, Mesh mesh, Vector3 position, Vector3 scale, Material material, bool castShadows = false)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localScale = scale;

            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return t;
        }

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

        static Material Get(Color color, Kind kind)
        {
            var key = (color, kind);
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Material material;
            if (kind == Kind.Glow && UnlitShader() != null)
            {
                material = new Material(UnlitShader());
            }
            else
            {
                material = new Material(LitBase());
                if (material.HasProperty(SmoothnessId))
                    material.SetFloat(SmoothnessId, kind == Kind.Shiny ? 0.8f : 0.15f);
            }

            material.name = $"Placeholder {kind} {ColorUtility.ToHtmlStringRGB(color)}";
            SetColor(material, color);

            Cache[key] = material;
            return material;
        }

        static Color WithAlpha(Color color)
        {
            color.a = 1f;
            return color;
        }

        static Material LitBase()
        {
            if (litBase == null)
            {
                litBase = Resources.Load<Material>(LitMaterialPath);
                if (litBase == null)
                {
                    // Sem o modelo, usa o material dos primitivos: certo no Editor, rosa no build.
                    Debug.LogError($"[RetroRunner] Material Resources/{LitMaterialPath} não encontrado. Use Retro Runner > Aplicar configurações do projeto.");
                    var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    litBase = probe.GetComponent<MeshRenderer>().sharedMaterial;
                    Object.Destroy(probe);
                }
            }

            return litBase;
        }

        static Shader UnlitShader()
        {
            if (unlitShader == null)
            {
                var template = Resources.Load<Material>(UnlitMaterialPath);
                unlitShader = template != null ? template.shader : Shader.Find("Universal Render Pipeline/Unlit");
            }
            return unlitShader;
        }
    }
}

namespace RetroRunner.World
{
    /// <summary>Malhas low-poly simples que os primitivos do Unity não têm (cone, pirâmide).</summary>
    public static class LowPolyMeshes
    {
        static readonly System.Collections.Generic.Dictionary<int, Mesh> Cones = new System.Collections.Generic.Dictionary<int, Mesh>();

        /// <summary>
        /// Cone de faces chapadas: base de raio 0,5 em Y = 0 e ponta em Y = 1.
        /// Com 4 lados vira pirâmide.
        /// </summary>
        public static Mesh Cone(int sides)
        {
            sides = Mathf.Clamp(sides, 3, 32);
            if (Cones.TryGetValue(sides, out var cached) && cached != null)
                return cached;

            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            var apex = new Vector3(0, 1, 0);
            float offset = sides == 4 ? Mathf.PI / 4f : 0f; // pirâmide com as faces alinhadas aos eixos

            for (int i = 0; i < sides; i++)
            {
                var a = Rim(i, sides, offset);
                var b = Rim(i + 1, sides, offset);

                // Lateral (vértices próprios para a face ficar chapada).
                int start = vertices.Count;
                vertices.Add(a);
                vertices.Add(apex);
                vertices.Add(b);
                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);

                // Base, virada para baixo.
                start = vertices.Count;
                vertices.Add(Vector3.zero);
                vertices.Add(a);
                vertices.Add(b);
                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
            }

            var mesh = new Mesh { name = sides == 4 ? "Pyramid" : $"Cone {sides}" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Cones[sides] = mesh;
            return mesh;
        }

        public static Mesh Pyramid() => Cone(4);

        static Vector3 Rim(int index, int sides, float offset)
        {
            float angle = offset + index * Mathf.PI * 2f / sides;
            return new Vector3(Mathf.Cos(angle) * 0.5f, 0, Mathf.Sin(angle) * 0.5f);
        }
    }
}
