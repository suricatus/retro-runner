using System.Collections.Generic;
using UnityEngine;

namespace RetroRunner.World
{
    /// <summary>
    /// Estrada infinita. O carro fica parado na origem e a estrada anda para trás; os trechos
    /// que saem da tela voltam para o fim com prédios sorteados de novo. Assim as coordenadas
    /// nunca crescem, mesmo depois de milhares de km (sem tremedeira de ponto flutuante).
    /// </summary>
    public sealed class EndlessRoad : MonoBehaviour
    {
        public const float SegmentLength = 24f;
        public const int SegmentCount = 14;
        const float RoadHalfWidth = 6f;
        const float RecycleBehindZ = -SegmentLength * 2f;
        const int BuildingsPerSide = 2;
        const int WindowBandsPerBuilding = 3;

        sealed class Building
        {
            public Transform body;
            public Transform[] bands;
            public float side; // -1 esquerda, +1 direita
            public float slotZ;
        }

        sealed class Segment
        {
            public Transform root;
            public readonly List<Building> buildings = new List<Building>();
        }

        readonly List<Segment> segments = new List<Segment>();
        System.Random random;
        WorldPalette palette;

        public void Build(WorldPalette worldPalette, int seed = 1234)
        {
            palette = worldPalette;
            random = new System.Random(seed);

            for (int i = 0; i < SegmentCount; i++)
            {
                var segment = CreateSegment(i);
                segment.root.localPosition = new Vector3(0, 0, RecycleBehindZ + i * SegmentLength);
                Randomize(segment);
                segments.Add(segment);
            }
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
                    Randomize(segment);
                }
                else
                {
                    segment.root.localPosition = position;
                }
            }
        }

        Segment CreateSegment(int index)
        {
            var segment = new Segment { root = new GameObject($"Segment {index:00}").transform };
            segment.root.SetParent(transform, false);
            var root = segment.root;
            float half = SegmentLength / 2f;

            Placeholder.Box("Asphalt", root, new Vector3(0, -0.05f, half), new Vector3(RoadHalfWidth * 2, 0.1f, SegmentLength), Placeholder.Lit(palette.asphalt));

            // Faixas tracejadas entre as 3 pistas.
            var marking = Placeholder.Glow(palette.laneMarking, 1.2f);
            foreach (float x in new[] { -2f, 2f })
            {
                for (float z = 1.5f; z < SegmentLength; z += 6f)
                    Placeholder.Box("Lane", root, new Vector3(x, 0.01f, z), new Vector3(0.15f, 0.02f, 3f), marking);
            }

            var sidewalk = Placeholder.Lit(palette.sidewalk);
            var post = Placeholder.Lit(palette.lampPost);
            var lamp = Placeholder.Glow(palette.lampLight, 3f);
            foreach (float side in new[] { -1f, 1f })
            {
                Placeholder.Box("Sidewalk", root, new Vector3(side * (RoadHalfWidth + 1f), 0.1f, half), new Vector3(2f, 0.2f, SegmentLength), sidewalk);

                float lampZ = side < 0 ? SegmentLength * 0.25f : SegmentLength * 0.75f;
                Placeholder.Cylinder("LampPost", root, new Vector3(side * (RoadHalfWidth + 0.4f), 2.5f, lampZ), new Vector3(0.15f, 2.5f, 0.15f), post);
                Placeholder.Box("LampLight", root, new Vector3(side * (RoadHalfWidth - 0.3f), 5f, lampZ), new Vector3(1.2f, 0.12f, 0.3f), lamp);

                for (int slot = 0; slot < BuildingsPerSide; slot++)
                {
                    var building = new Building
                    {
                        side = side,
                        slotZ = (slot + 0.5f) * SegmentLength / BuildingsPerSide,
                        body = Placeholder.Box("Building", root, Vector3.zero, Vector3.one, Placeholder.Lit(palette.buildings[0])),
                        bands = new Transform[WindowBandsPerBuilding],
                    };
                    for (int b = 0; b < WindowBandsPerBuilding; b++)
                        building.bands[b] = Placeholder.Box("Windows", root, Vector3.zero, Vector3.one, Placeholder.Glow(palette.windowLights[0]));
                    segment.buildings.Add(building);
                }
            }

            return segment;
        }

        void Randomize(Segment segment)
        {
            foreach (var building in segment.buildings)
            {
                // Às vezes deixa um vão entre os prédios.
                bool present = random.NextDouble() > 0.15;
                building.body.gameObject.SetActive(present);
                if (!present)
                {
                    foreach (var band in building.bands)
                        band.gameObject.SetActive(false);
                    continue;
                }

                float width = Range(6f, 11f);   // eixo x (afastando da estrada)
                float depth = Range(8f, 11.5f); // eixo z (ao longo da estrada)
                float height = Range(8f, 42f);
                float gap = Range(2.5f, 6f);
                float centerX = building.side * (RoadHalfWidth + 2f + gap + width / 2f);

                building.body.localPosition = new Vector3(centerX, height / 2f, building.slotZ);
                building.body.localScale = new Vector3(width, height, depth);
                Placeholder.SetMaterial(building.body, Placeholder.Lit(Pick(palette.buildings)));

                // Faixas de janelas acesas na fachada virada para a estrada.
                float facadeX = centerX - building.side * (width / 2f + 0.05f);
                int bandCount = random.Next(0, WindowBandsPerBuilding + 1);
                var bandMaterial = Placeholder.Glow(Pick(palette.windowLights), 1.8f);
                for (int b = 0; b < building.bands.Length; b++)
                {
                    var band = building.bands[b];
                    bool active = b < bandCount && height > 10f;
                    band.gameObject.SetActive(active);
                    if (!active)
                        continue;

                    float y = Mathf.Lerp(3f, height - 2f, (b + 1f) / (bandCount + 1f));
                    band.localPosition = new Vector3(facadeX, y, building.slotZ);
                    band.localScale = new Vector3(0.1f, 0.5f, depth * 0.8f);
                    Placeholder.SetMaterial(band, bandMaterial);
                }
            }
        }

        float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);

        T Pick<T>(T[] items) => items[random.Next(items.Length)];
    }
}
