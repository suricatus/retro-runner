using System.Collections.Generic;
using UnityEngine;

namespace RetroRunner.World
{
    /// <summary>Asfalto e faixas da estrada de um cenário.</summary>
    public sealed class RoadStyle
    {
        public Color asphalt;
        public Color lanes;

        /// <summary>Linhas contínuas nas bordas. Alfa 0 = sem linhas.</summary>
        public Color edges = Color.clear;

        /// <summary>Brilho das faixas de dia (1 = igual à noite).</summary>
        public float paintDayLevel = 0.85f;
    }

    /// <summary>O que o cenário muda no céu: montanhas no horizonte e o sol listrado.</summary>
    public sealed class SkyStyle
    {
        /// <summary>Altura das montanhas (0 = sem montanhas; 0,1 ≈ 6°).</summary>
        public float mountainHeight;

        public Color mountainColor = new Color(0.2f, 0.2f, 0.25f);

        /// <summary>Contorno neon nas montanhas (preto = sem contorno).</summary>
        public Color mountainRim = Color.black;

        /// <summary>Quanto de montanha em cada lado (0 a 1). O litoral tem mar à direita.</summary>
        public float mountainLeft = 1f;
        public float mountainRight = 1f;

        public bool sunStripes;
    }

    /// <summary>
    /// Um cenário: estrada, céu e o que fica dos lados. Cada trecho da estrada recebe um
    /// <see cref="SegmentDecor"/>, montado uma vez e sorteado de novo sempre que o trecho
    /// volta para o fim da estrada (sem criar nem destruir objetos durante o jogo).
    /// </summary>
    public abstract class SceneryStyle
    {
        protected const float SegmentLength = EndlessRoad.SegmentLength;
        protected const float RoadHalfWidth = EndlessRoad.RoadHalfWidth;
        protected static readonly float[] Sides = { -1f, 1f };

        public abstract string Id { get; }
        public abstract RoadStyle Road { get; }
        public abstract SkyStyle Sky { get; }

        /// <summary>Monta a decoração fixa de um trecho (filha de <paramref name="root"/>).</summary>
        public abstract SegmentDecor CreateDecor(Transform root, NightGlow glow);

        /// <summary>Cenário pelo id do catálogo (desconhecido = cidade).</summary>
        public static SceneryStyle Create(string id)
        {
            switch (id)
            {
                case "forest": return new ForestScenery();
                case "coast": return new CoastScenery();
                case "desert": return new DesertScenery();
                case "neon": return new NeonScenery();
                default: return new CityScenery();
            }
        }

        /// <summary>Chão dos dois lados, de <paramref name="fromX"/> a <paramref name="toX"/> metros do centro.</summary>
        protected static void Ground(Transform root, Material material, float fromX, float toX, float topY = -0.05f)
        {
            foreach (float side in Sides)
                GroundSide(root, material, side, fromX, toX, topY);
        }

        protected static Transform GroundSide(Transform root, Material material, float side, float fromX, float toX, float topY = -0.05f)
        {
            float width = toX - fromX;
            return Placeholder.Box("Ground", root, new Vector3(side * (fromX + width / 2f), topY - 0.05f, SegmentLength / 2f),
                new Vector3(width, 0.1f, SegmentLength), material);
        }

        /// <summary>Poste de rua com a luz que acende à noite.</summary>
        protected static void LampPost(Transform root, NightGlow glow, float side, float z, Color post, Color light)
        {
            Placeholder.Cylinder("LampPost", root, new Vector3(side * (RoadHalfWidth + 0.4f), 2.5f, z), new Vector3(0.15f, 2.5f, 0.15f), Placeholder.Lit(post));
            Placeholder.Box("LampLight", root, new Vector3(side * (RoadHalfWidth - 0.3f), 5f, z), new Vector3(1.2f, 0.12f, 0.3f), glow.Get(light, 3f, 0.08f));
        }

        protected static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

        protected static T Pick<T>(System.Random random, T[] items) => items[random.Next(items.Length)];

        protected static bool Chance(System.Random random, double probability) => random.NextDouble() < probability;
    }

    public abstract class SegmentDecor
    {
        /// <summary>Sorteia de novo posição, tamanho e cor das peças do trecho.</summary>
        public abstract void Randomize(System.Random random);
    }

    /// <summary>
    /// Materiais de luz do cenário (janelas, postes, neon, faixas) que acendem à noite e
    /// ficam fracos de dia. Cada cenário montado tem o seu; ao trocar de cenário são destruídos.
    /// </summary>
    public sealed class NightGlow
    {
        struct Entry
        {
            public Material material;
            public Color color;
            public float dayLevel;
        }

        readonly List<Entry> entries = new List<Entry>();
        readonly Dictionary<(Color, float), Material> cache = new Dictionary<(Color, float), Material>();
        float lights = 1f;

        /// <param name="dayLevel">Brilho de dia, de 0 (apagado) a 1 (igual à noite).</param>
        public Material Get(Color color, float intensity, float dayLevel)
        {
            var hdr = color * intensity;
            hdr.a = 1f;
            var key = (hdr, dayLevel);
            if (cache.TryGetValue(key, out var material))
                return material;

            material = Placeholder.CreateGlow(Level(hdr, dayLevel));
            entries.Add(new Entry { material = material, color = hdr, dayLevel = dayLevel });
            cache[key] = material;
            return material;
        }

        /// <summary>0 = dia, 1 = noite.</summary>
        public void SetLights01(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Abs(value - lights) < 0.002f)
                return;

            lights = value;
            foreach (var entry in entries)
                Placeholder.SetColor(entry.material, Level(entry.color, entry.dayLevel));
        }

        public void Clear()
        {
            foreach (var entry in entries)
            {
                if (entry.material != null)
                    Object.Destroy(entry.material);
            }
            entries.Clear();
            cache.Clear();
        }

        Color Level(Color hdr, float dayLevel)
        {
            var color = hdr * Mathf.Lerp(dayLevel, 1f, lights);
            color.a = 1f;
            return color;
        }
    }
}
