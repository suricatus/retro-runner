using System.Collections.Generic;
using UnityEngine;

namespace RetroRunner.World
{
    /// <summary>
    /// Estrada infinita. O carro fica parado na origem e a estrada anda para trás; os trechos
    /// que saem da tela voltam para o fim com a decoração sorteada de novo. Assim as
    /// coordenadas nunca crescem, mesmo depois de milhares de km (sem tremedeira de ponto
    /// flutuante).
    ///
    /// O que fica dos lados vem do cenário (<see cref="SceneryStyle"/>). Trocar de cenário
    /// remonta os trechos no mesmo lugar.
    /// </summary>
    public sealed class EndlessRoad : MonoBehaviour
    {
        public const float SegmentLength = 24f;
        public const float RoadHalfWidth = 6f;

        /// <summary>Uns 290 m à frente e 96 m atrás (a câmera do menu às vezes olha para trás).</summary>
        public const int SegmentCount = 16;

        const float RecycleBehindZ = -SegmentLength * 4f;
        const float LaneX = 2f;
        const float EdgeX = RoadHalfWidth - 0.3f;

        sealed class Segment
        {
            public Transform root;
            public SegmentDecor decor;
        }

        readonly List<Segment> segments = new List<Segment>();
        readonly NightGlow glow = new NightGlow();
        System.Random random;
        SceneryStyle style;
        float lights = 1f;

        public SceneryStyle Style => style;

        /// <summary>Monta (ou remonta) a estrada com o cenário dado, mantendo a posição dos trechos.</summary>
        public void Build(SceneryStyle sceneryStyle, int seed = 1234)
        {
            float phase = 0f;
            if (segments.Count > 0)
            {
                float minZ = float.MaxValue;
                foreach (var segment in segments)
                    minZ = Mathf.Min(minZ, segment.root.localPosition.z);
                phase = minZ - RecycleBehindZ;
            }

            Clear();
            style = sceneryStyle;
            random = new System.Random(seed);

            for (int i = 0; i < SegmentCount; i++)
            {
                var segment = CreateSegment(i);
                segment.root.localPosition = new Vector3(0, 0, RecycleBehindZ + phase + i * SegmentLength);
                segment.decor.Randomize(random);
                segments.Add(segment);
            }

            glow.SetLights01(lights);
        }

        /// <summary>Acende (1, noite) ou apaga (0, dia) postes, janelas e neon.</summary>
        public void SetLights01(float value)
        {
            lights = value;
            glow.SetLights01(value);
        }

        /// <summary>Move a estrada para trás pela distância percorrida neste quadro.</summary>
        public void Advance(float meters)
        {
            if (meters <= 0)
                return;

            foreach (var segment in segments)
            {
                var position = segment.root.localPosition;
                position.z -= meters;

                if (position.z < RecycleBehindZ)
                {
                    position.z += SegmentCount * SegmentLength;
                    segment.root.localPosition = position;
                    segment.decor.Randomize(random);
                }
                else
                {
                    segment.root.localPosition = position;
                }
            }
        }

        void OnDestroy() => glow.Clear();

        void Clear()
        {
            foreach (var segment in segments)
            {
                if (segment.root != null)
                    Destroy(segment.root.gameObject);
            }
            segments.Clear();
            glow.Clear();
        }

        Segment CreateSegment(int index)
        {
            var root = new GameObject($"Segment {index:00}").transform;
            root.SetParent(transform, false);
            BuildRoad(root, style.Road);
            return new Segment { root = root, decor = style.CreateDecor(root, glow) };
        }

        void BuildRoad(Transform root, RoadStyle road)
        {
            float half = SegmentLength / 2f;
            Placeholder.Box("Asphalt", root, new Vector3(0, -0.05f, half), new Vector3(RoadHalfWidth * 2, 0.1f, SegmentLength), Placeholder.Lit(road.asphalt));

            // Faixas tracejadas entre as 3 pistas.
            var lanes = glow.Get(road.lanes, 1.2f, road.paintDayLevel);
            foreach (float x in new[] { -LaneX, LaneX })
            {
                for (float z = 1.5f; z < SegmentLength; z += 6f)
                    Placeholder.Box("Lane", root, new Vector3(x, 0.01f, z), new Vector3(0.15f, 0.02f, 3f), lanes);
            }

            if (road.edges.a > 0f)
            {
                var edges = glow.Get(road.edges, 1.2f, road.paintDayLevel);
                foreach (float side in new[] { -1f, 1f })
                    Placeholder.Box("Edge", root, new Vector3(side * EdgeX, 0.01f, half), new Vector3(0.15f, 0.02f, SegmentLength), edges);
            }
        }
    }
}
