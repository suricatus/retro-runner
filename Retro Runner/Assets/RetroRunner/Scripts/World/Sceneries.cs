using System.Collections.Generic;
using UnityEngine;

namespace RetroRunner.World
{
    /// <summary>Cidade: prédios com janelas acesas, calçadas e postes. É o cenário inicial.</summary>
    public sealed class CityScenery : SceneryStyle
    {
        const int BuildingsPerSide = 2;
        const int WindowBandsPerBuilding = 3;

        static readonly Color[] BuildingColors =
        {
            new Color(0.2f, 0.14f, 0.3f),
            new Color(0.26f, 0.17f, 0.36f),
            new Color(0.15f, 0.14f, 0.25f),
            new Color(0.32f, 0.2f, 0.38f),
            new Color(0.18f, 0.22f, 0.32f),
        };

        static readonly Color[] WindowColors =
        {
            new Color(0.1f, 0.9f, 1f),
            new Color(1f, 0.25f, 0.75f),
            new Color(1f, 0.78f, 0.35f),
        };

        public override string Id => "city";

        public override RoadStyle Road { get; } = new RoadStyle
        {
            asphalt = new Color(0.07f, 0.06f, 0.09f),
            lanes = new Color(1f, 0.85f, 0.55f),
        };

        public override SkyStyle Sky { get; } = new SkyStyle
        {
            mountainHeight = 0.06f,
            mountainColor = new Color(0.3f, 0.24f, 0.4f),
        };

        public override SegmentDecor CreateDecor(Transform root, NightGlow glow) => new Decor(root, glow);

        sealed class Building
        {
            public Transform body;
            public Transform[] bands;
            public float side;
            public float slotZ;
        }

        sealed class Decor : SegmentDecor
        {
            readonly List<Building> buildings = new List<Building>();
            readonly Material[] windows;

            public Decor(Transform root, NightGlow glow)
            {
                windows = new Material[WindowColors.Length];
                for (int i = 0; i < windows.Length; i++)
                    windows[i] = glow.Get(WindowColors[i], 1.8f, 0.1f);

                Ground(root, Placeholder.Lit(new Color(0.1f, 0.09f, 0.13f)), RoadHalfWidth + 2f, 70f);
                var sidewalk = Placeholder.Lit(new Color(0.22f, 0.18f, 0.27f));

                foreach (float side in Sides)
                {
                    Placeholder.Box("Sidewalk", root, new Vector3(side * (RoadHalfWidth + 1f), 0.1f, SegmentLength / 2f), new Vector3(2f, 0.2f, SegmentLength), sidewalk);
                    float lampZ = side < 0 ? SegmentLength * 0.25f : SegmentLength * 0.75f;
                    LampPost(root, glow, side, lampZ, new Color(0.12f, 0.1f, 0.15f), new Color(1f, 0.75f, 0.45f));

                    for (int slot = 0; slot < BuildingsPerSide; slot++)
                    {
                        var building = new Building
                        {
                            side = side,
                            slotZ = (slot + 0.5f) * SegmentLength / BuildingsPerSide,
                            body = Placeholder.Box("Building", root, Vector3.zero, Vector3.one, Placeholder.Lit(BuildingColors[0])),
                            bands = new Transform[WindowBandsPerBuilding],
                        };
                        for (int b = 0; b < WindowBandsPerBuilding; b++)
                            building.bands[b] = Placeholder.Box("Windows", root, Vector3.zero, Vector3.one, windows[0]);
                        buildings.Add(building);
                    }
                }
            }

            public override void Randomize(System.Random random)
            {
                foreach (var building in buildings)
                {
                    // Às vezes deixa um vão entre os prédios.
                    bool present = !Chance(random, 0.15);
                    building.body.gameObject.SetActive(present);
                    if (!present)
                    {
                        foreach (var band in building.bands)
                            band.gameObject.SetActive(false);
                        continue;
                    }

                    float width = Range(random, 6f, 11f);   // eixo x (afastando da estrada)
                    float depth = Range(random, 8f, 11.5f); // eixo z (ao longo da estrada)
                    float height = Range(random, 8f, 42f);
                    float gap = Range(random, 2.5f, 6f);
                    float centerX = building.side * (RoadHalfWidth + 2f + gap + width / 2f);

                    building.body.localPosition = new Vector3(centerX, height / 2f, building.slotZ);
                    building.body.localScale = new Vector3(width, height, depth);
                    Placeholder.SetMaterial(building.body, Placeholder.Lit(Pick(random, BuildingColors)));

                    // Faixas de janelas na fachada virada para a estrada.
                    float facadeX = centerX - building.side * (width / 2f + 0.05f);
                    int bandCount = random.Next(0, WindowBandsPerBuilding + 1);
                    var bandMaterial = Pick(random, windows);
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
        }
    }

    /// <summary>Serra: pinheiros, pedras e montanhas. Sem postes: à noite só os faróis iluminam.</summary>
    public sealed class ForestScenery : SceneryStyle
    {
        const int TreesPerSide = 6;

        static readonly Color[] LeafColors =
        {
            new Color(0.1f, 0.28f, 0.14f),
            new Color(0.14f, 0.34f, 0.12f),
            new Color(0.08f, 0.22f, 0.17f),
        };

        static readonly Color TrunkColor = new Color(0.28f, 0.17f, 0.1f);
        static readonly Color RockColor = new Color(0.36f, 0.36f, 0.38f);

        public override string Id => "forest";

        public override RoadStyle Road { get; } = new RoadStyle
        {
            asphalt = new Color(0.1f, 0.1f, 0.11f),
            lanes = new Color(1f, 0.85f, 0.4f),
            edges = new Color(0.92f, 0.92f, 0.88f),
        };

        public override SkyStyle Sky { get; } = new SkyStyle
        {
            mountainHeight = 0.16f,
            mountainColor = new Color(0.22f, 0.32f, 0.36f),
        };

        public override SegmentDecor CreateDecor(Transform root, NightGlow glow) => new Decor(root);

        sealed class Tree
        {
            public Transform trunk;
            public Transform lower;
            public Transform upper;
            public float side;
            public int slot;
        }

        sealed class Decor : SegmentDecor
        {
            readonly List<Tree> trees = new List<Tree>();
            readonly List<(Transform rock, float side)> rocks = new List<(Transform, float)>();

            public Decor(Transform root)
            {
                Ground(root, Placeholder.Lit(new Color(0.3f, 0.28f, 0.24f)), RoadHalfWidth, RoadHalfWidth + 1.5f);
                Ground(root, Placeholder.Lit(new Color(0.17f, 0.3f, 0.12f)), RoadHalfWidth + 1.5f, 90f);

                var cone = LowPolyMeshes.Cone(7);
                var trunk = Placeholder.Lit(TrunkColor);
                var leaves = Placeholder.Lit(LeafColors[0]);
                foreach (float side in Sides)
                {
                    for (int i = 0; i < TreesPerSide; i++)
                    {
                        trees.Add(new Tree
                        {
                            side = side,
                            slot = i,
                            trunk = Placeholder.Cylinder("Trunk", root, Vector3.zero, Vector3.one, trunk),
                            lower = Placeholder.MeshPart("Leaves", root, cone, Vector3.zero, Vector3.one, leaves),
                            upper = Placeholder.MeshPart("Leaves", root, cone, Vector3.zero, Vector3.one, leaves),
                        });
                    }
                    rocks.Add((Placeholder.Box("Rock", root, Vector3.zero, Vector3.one, Placeholder.Lit(RockColor)), side));
                }
            }

            public override void Randomize(System.Random random)
            {
                foreach (var tree in trees)
                {
                    bool present = !Chance(random, 0.15);
                    tree.trunk.gameObject.SetActive(present);
                    tree.lower.gameObject.SetActive(present);
                    tree.upper.gameObject.SetActive(present);
                    if (!present)
                        continue;

                    float s = Range(random, 0.7f, 1.5f);
                    float x = tree.side * Range(random, RoadHalfWidth + 3f, 45f);
                    float z = (tree.slot + Range(random, 0.1f, 0.9f)) * SegmentLength / TreesPerSide;
                    float trunkHeight = 1.4f * s;
                    var yaw = Quaternion.Euler(0, Range(random, 0f, 360f), 0);

                    tree.trunk.localPosition = new Vector3(x, trunkHeight / 2f, z);
                    tree.trunk.localScale = new Vector3(0.35f * s, trunkHeight / 2f, 0.35f * s);
                    tree.lower.localPosition = new Vector3(x, trunkHeight * 0.6f, z);
                    tree.lower.localScale = new Vector3(3.2f * s, 3.6f * s, 3.2f * s);
                    tree.lower.localRotation = yaw;
                    tree.upper.localPosition = new Vector3(x, trunkHeight * 0.6f + 1.8f * s, z);
                    tree.upper.localScale = new Vector3(2.2f * s, 2.8f * s, 2.2f * s);
                    tree.upper.localRotation = yaw;

                    var leaves = Placeholder.Lit(Pick(random, LeafColors));
                    Placeholder.SetMaterial(tree.lower, leaves);
                    Placeholder.SetMaterial(tree.upper, leaves);
                }

                foreach (var (rock, side) in rocks)
                    PlaceRock(rock, side, random, RoadHalfWidth + 1.8f, 14f);
            }
        }

        internal static void PlaceRock(Transform rock, float side, System.Random random, float minX, float maxX)
        {
            var size = new Vector3(Range(random, 0.8f, 2.2f), Range(random, 0.5f, 1.4f), Range(random, 0.8f, 2f));
            rock.localScale = size;
            rock.localPosition = new Vector3(side * Range(random, minX, maxX), size.y * 0.3f, Range(random, 2f, SegmentLength - 2f));
            rock.localRotation = Quaternion.Euler(Range(random, -12f, 12f), Range(random, 0f, 90f), Range(random, -12f, 12f));
        }
    }

    /// <summary>Litoral: calçadão com palmeiras e casinhas à esquerda, mar à direita.</summary>
    public sealed class CoastScenery : SceneryStyle
    {
        const float SeaFromX = 14f;
        const int PalmsLeft = 3;

        static readonly Color[] HouseColors =
        {
            new Color(0.95f, 0.75f, 0.7f),
            new Color(0.65f, 0.88f, 0.85f),
            new Color(0.98f, 0.9f, 0.6f),
            new Color(0.8f, 0.75f, 0.95f),
        };

        static readonly Color Sand = new Color(0.88f, 0.78f, 0.56f);

        public override string Id => "coast";

        public override RoadStyle Road { get; } = new RoadStyle
        {
            asphalt = new Color(0.11f, 0.11f, 0.12f),
            lanes = new Color(1f, 1f, 0.95f),
        };

        public override SkyStyle Sky { get; } = new SkyStyle
        {
            mountainHeight = 0.1f,
            mountainColor = new Color(0.28f, 0.36f, 0.3f),
            mountainLeft = 1f,
            mountainRight = 0f,
        };

        public override SegmentDecor CreateDecor(Transform root, NightGlow glow) => new Decor(root, glow);

        sealed class Decor : SegmentDecor
        {
            readonly List<Palm> leftPalms = new List<Palm>();
            readonly Palm rightPalm;
            readonly Transform house;
            readonly Transform roof;

            public Decor(Transform root, NightGlow glow)
            {
                var sand = Placeholder.Lit(Sand);
                var palmTrunk = Placeholder.Lit(new Color(0.45f, 0.32f, 0.2f));
                var palmLeaves = Placeholder.Lit(new Color(0.18f, 0.5f, 0.2f));

                // Esquerda: calçadão, poste, areia, palmeiras e uma casinha de vez em quando.
                Placeholder.Box("Promenade", root, new Vector3(-(RoadHalfWidth + 1f), 0.1f, SegmentLength / 2f), new Vector3(2f, 0.2f, SegmentLength), Placeholder.Lit(new Color(0.6f, 0.56f, 0.5f)));
                GroundSide(root, sand, -1f, RoadHalfWidth + 2f, 90f);
                LampPost(root, glow, -1f, SegmentLength * 0.5f, new Color(0.85f, 0.85f, 0.88f), new Color(1f, 0.85f, 0.6f));
                for (int i = 0; i < PalmsLeft; i++)
                    leftPalms.Add(new Palm(root, palmTrunk, palmLeaves));
                house = Placeholder.Box("House", root, Vector3.zero, Vector3.one, Placeholder.Lit(HouseColors[0]));
                roof = Placeholder.MeshPart("Roof", root, LowPolyMeshes.Pyramid(), Vector3.zero, Vector3.one, Placeholder.Lit(new Color(0.75f, 0.3f, 0.22f)));

                // Direita: mureta, faixa de areia, espuma e mar.
                Placeholder.Box("Wall", root, new Vector3(RoadHalfWidth + 0.3f, 0.3f, SegmentLength / 2f), new Vector3(0.3f, 0.6f, SegmentLength), Placeholder.Lit(new Color(0.9f, 0.9f, 0.88f)));
                float beachWidth = SeaFromX - (RoadHalfWidth + 0.45f);
                Placeholder.Box("Beach", root, new Vector3(RoadHalfWidth + 0.45f + beachWidth / 2f, -0.33f, SegmentLength / 2f), new Vector3(beachWidth, 0.56f, SegmentLength), sand);
                Placeholder.Box("Foam", root, new Vector3(SeaFromX + 0.5f, -0.37f, SegmentLength / 2f), new Vector3(1.2f, 0.05f, SegmentLength), Placeholder.Lit(new Color(0.92f, 0.95f, 0.98f)));
                GroundSide(root, Placeholder.Shiny(new Color(0.05f, 0.3f, 0.45f)), 1f, SeaFromX, 300f, topY: -0.4f);
                rightPalm = new Palm(root, palmTrunk, palmLeaves);
            }

            public override void Randomize(System.Random random)
            {
                for (int i = 0; i < leftPalms.Count; i++)
                {
                    var palm = leftPalms[i];
                    bool present = !Chance(random, 0.25);
                    palm.SetActive(present);
                    if (present)
                    {
                        float z = (i + Range(random, 0.15f, 0.85f)) * SegmentLength / leftPalms.Count;
                        palm.Place(new Vector3(-Range(random, RoadHalfWidth + 3f, 16f), 0f, z), Range(random, 4.5f, 7.5f), Range(random, 6f, 22f), Range(random, 0f, 360f), Range(random, 0f, 60f));
                    }
                }

                bool rightPresent = Chance(random, 0.5);
                rightPalm.SetActive(rightPresent);
                if (rightPresent)
                    rightPalm.Place(new Vector3(Range(random, RoadHalfWidth + 2.5f, SeaFromX - 2f), -0.05f, Range(random, 3f, SegmentLength - 3f)), Range(random, 4.5f, 7f), Range(random, 10f, 25f), Range(random, 30f, 150f), Range(random, 0f, 60f));

                bool hasHouse = Chance(random, 0.4);
                house.gameObject.SetActive(hasHouse);
                roof.gameObject.SetActive(hasHouse);
                if (hasHouse)
                {
                    float width = Range(random, 5f, 8f);
                    float height = Range(random, 2.8f, 4.5f);
                    float depth = Range(random, 5f, 8f);
                    float x = -Range(random, 18f, 30f);
                    float z = Range(random, depth / 2f, SegmentLength - depth / 2f);
                    house.localPosition = new Vector3(x, height / 2f, z);
                    house.localScale = new Vector3(width, height, depth);
                    Placeholder.SetMaterial(house, Placeholder.Lit(Pick(random, HouseColors)));
                    roof.localPosition = new Vector3(x, height, z);
                    roof.localScale = new Vector3(width * 1.2f, height * 0.5f, depth * 1.2f);
                }
            }
        }
    }

    /// <summary>Deserto: cactos, pedras, mesas de pedra ao longe e postes de telégrafo.</summary>
    public sealed class DesertScenery : SceneryStyle
    {
        const int CactiPerSide = 3;
        const int RocksPerSide = 2;

        static readonly Color[] MesaColors =
        {
            new Color(0.66f, 0.34f, 0.2f),
            new Color(0.72f, 0.42f, 0.25f),
            new Color(0.58f, 0.3f, 0.22f),
        };

        public override string Id => "desert";

        public override RoadStyle Road { get; } = new RoadStyle
        {
            asphalt = new Color(0.16f, 0.13f, 0.13f),
            lanes = new Color(1f, 0.8f, 0.3f),
            edges = new Color(0.95f, 0.9f, 0.8f),
        };

        public override SkyStyle Sky { get; } = new SkyStyle
        {
            mountainHeight = 0.075f,
            mountainColor = new Color(0.6f, 0.36f, 0.27f),
        };

        public override SegmentDecor CreateDecor(Transform root, NightGlow glow) => new Decor(root);

        sealed class Cactus
        {
            public Transform trunk;
            public Transform[] stubs;
            public Transform[] arms;
            public float side;
            public int slot;
        }

        sealed class Decor : SegmentDecor
        {
            readonly List<Cactus> cacti = new List<Cactus>();
            readonly List<(Transform rock, float side)> rocks = new List<(Transform, float)>();
            readonly List<(Transform mesa, float side)> mesas = new List<(Transform, float)>();

            public Decor(Transform root)
            {
                Ground(root, Placeholder.Lit(new Color(0.62f, 0.45f, 0.3f)), RoadHalfWidth, RoadHalfWidth + 1.2f);
                Ground(root, Placeholder.Lit(new Color(0.84f, 0.62f, 0.4f)), RoadHalfWidth + 1.2f, 140f);

                // Poste de telégrafo à direita, um por trecho.
                var wood = Placeholder.Lit(new Color(0.3f, 0.2f, 0.12f));
                Placeholder.Cylinder("TelegraphPole", root, new Vector3(RoadHalfWidth + 2.5f, 3.5f, SegmentLength * 0.5f), new Vector3(0.2f, 3.5f, 0.2f), wood);
                Placeholder.Box("Crossbar", root, new Vector3(RoadHalfWidth + 2.5f, 6.6f, SegmentLength * 0.5f), new Vector3(1.8f, 0.12f, 0.12f), wood);

                var green = Placeholder.Lit(new Color(0.25f, 0.42f, 0.2f));
                var rock = Placeholder.Lit(new Color(0.55f, 0.32f, 0.22f));
                foreach (float side in Sides)
                {
                    for (int i = 0; i < CactiPerSide; i++)
                    {
                        var cactus = new Cactus { side = side, slot = i, stubs = new Transform[2], arms = new Transform[2] };
                        cactus.trunk = Placeholder.Cylinder("Cactus", root, Vector3.zero, Vector3.one, green);
                        for (int a = 0; a < 2; a++)
                        {
                            cactus.stubs[a] = Placeholder.Cylinder("CactusArm", root, Vector3.zero, Vector3.one, green);
                            cactus.stubs[a].localRotation = Quaternion.Euler(0, 0, 90);
                            cactus.arms[a] = Placeholder.Cylinder("CactusArm", root, Vector3.zero, Vector3.one, green);
                        }
                        cacti.Add(cactus);
                    }

                    for (int i = 0; i < RocksPerSide; i++)
                        rocks.Add((Placeholder.Box("Rock", root, Vector3.zero, Vector3.one, rock), side));
                    mesas.Add((Placeholder.Box("Mesa", root, Vector3.zero, Vector3.one, Placeholder.Lit(MesaColors[0])), side));
                }
            }

            public override void Randomize(System.Random random)
            {
                foreach (var cactus in cacti)
                {
                    bool present = !Chance(random, 0.2);
                    cactus.trunk.gameObject.SetActive(present);
                    float height = Range(random, 2.2f, 4.5f);
                    float x = cactus.side * Range(random, RoadHalfWidth + 3f, 40f);
                    float z = (cactus.slot + Range(random, 0.15f, 0.85f)) * SegmentLength / CactiPerSide;
                    cactus.trunk.localPosition = new Vector3(x, height / 2f, z);
                    cactus.trunk.localScale = new Vector3(0.55f, height / 2f, 0.55f);

                    for (int a = 0; a < 2; a++)
                    {
                        bool arm = present && Chance(random, 0.65);
                        cactus.stubs[a].gameObject.SetActive(arm);
                        cactus.arms[a].gameObject.SetActive(arm);
                        if (!arm)
                            continue;

                        float dir = a == 0 ? -1f : 1f;
                        float y = Range(random, 0.35f, 0.65f) * height;
                        float up = Range(random, 0.7f, 1.5f);
                        cactus.stubs[a].localPosition = new Vector3(x + dir * 0.45f, y, z);
                        cactus.stubs[a].localScale = new Vector3(0.32f, 0.25f, 0.32f);
                        cactus.arms[a].localPosition = new Vector3(x + dir * 0.7f, y + up / 2f - 0.1f, z);
                        cactus.arms[a].localScale = new Vector3(0.32f, up / 2f, 0.32f);
                    }
                }

                foreach (var (rock, side) in rocks)
                    ForestScenery.PlaceRock(rock, side, random, RoadHalfWidth + 2f, 30f);

                foreach (var (mesa, side) in mesas)
                {
                    bool present = Chance(random, 0.45);
                    mesa.gameObject.SetActive(present);
                    if (!present)
                        continue;

                    var size = new Vector3(Range(random, 20f, 45f), Range(random, 12f, 32f), Range(random, 16f, 22f));
                    mesa.localScale = size;
                    mesa.localPosition = new Vector3(side * Range(random, 60f, 110f), size.y / 2f, SegmentLength / 2f);
                    Placeholder.SetMaterial(mesa, Placeholder.Lit(Pick(random, MesaColors)));
                }
            }
        }
    }

    /// <summary>
    /// Grade neon: chão escuro com linhas que brilham, pirâmides, palmeiras em silhueta,
    /// arcos de neon sobre a estrada e o sol listrado no horizonte.
    /// </summary>
    public sealed class NeonScenery : SceneryStyle
    {
        const float GridSpacing = 6f;
        const int GridLinesPerSide = 9;

        static readonly Color GridColor = new Color(0.75f, 0.2f, 1f);
        static readonly Color[] ArchColors = { new Color(0.1f, 0.9f, 1f), new Color(1f, 0.2f, 0.7f) };
        static readonly Color Silhouette = new Color(0.05f, 0.02f, 0.08f);

        public override string Id => "neon";

        public override RoadStyle Road { get; } = new RoadStyle
        {
            asphalt = new Color(0.03f, 0.02f, 0.05f),
            lanes = new Color(0.1f, 0.9f, 1f),
            edges = new Color(1f, 0.2f, 0.7f),
            paintDayLevel = 0.8f,
        };

        public override SkyStyle Sky { get; } = new SkyStyle
        {
            mountainHeight = 0.12f,
            mountainColor = new Color(0.1f, 0.03f, 0.16f),
            mountainRim = new Color(1f, 0.25f, 0.75f) * 2.2f,
            sunStripes = true,
        };

        public override SegmentDecor CreateDecor(Transform root, NightGlow glow) => new Decor(root, glow);

        sealed class Decor : SegmentDecor
        {
            readonly List<(Transform pyramid, float side)> pyramids = new List<(Transform, float)>();
            readonly List<(Palm palm, float side)> palms = new List<(Palm, float)>();
            readonly Transform[] arch = new Transform[3];
            readonly Material[] archMaterials;

            public Decor(Transform root, NightGlow glow)
            {
                Ground(root, Placeholder.Lit(new Color(0.035f, 0.02f, 0.06f)), RoadHalfWidth, 90f);

                // Linhas da grade: ao longo da estrada e atravessadas, a cada 6 m.
                var line = glow.Get(GridColor, 1.6f, 0.55f);
                float gridFrom = RoadHalfWidth + 3f;
                float gridWidth = GridSpacing * (GridLinesPerSide - 1);
                foreach (float side in Sides)
                {
                    for (int k = 0; k < GridLinesPerSide; k++)
                        Placeholder.Box("GridLine", root, new Vector3(side * (gridFrom + k * GridSpacing), -0.03f, SegmentLength / 2f), new Vector3(0.1f, 0.03f, SegmentLength), line);
                    for (float z = 0; z < SegmentLength; z += GridSpacing)
                        Placeholder.Box("GridLine", root, new Vector3(side * (gridFrom + gridWidth / 2f), -0.03f, z), new Vector3(gridWidth + 0.1f, 0.03f, 0.1f), line);

                    pyramids.Add((Placeholder.MeshPart("Pyramid", root, LowPolyMeshes.Pyramid(), Vector3.zero, Vector3.one, Placeholder.Lit(new Color(0.07f, 0.03f, 0.12f))), side));
                    var dark = Placeholder.Lit(Silhouette);
                    palms.Add((new Palm(root, dark, dark), side));
                }

                archMaterials = new Material[ArchColors.Length];
                for (int i = 0; i < ArchColors.Length; i++)
                    archMaterials[i] = glow.Get(ArchColors[i], 2.2f, 0.7f);

                float archX = RoadHalfWidth + 0.6f;
                arch[0] = Placeholder.Box("ArchPost", root, new Vector3(-archX, 3.5f, SegmentLength / 2f), new Vector3(0.3f, 7f, 0.3f), archMaterials[0]);
                arch[1] = Placeholder.Box("ArchPost", root, new Vector3(archX, 3.5f, SegmentLength / 2f), new Vector3(0.3f, 7f, 0.3f), archMaterials[0]);
                arch[2] = Placeholder.Box("ArchBar", root, new Vector3(0, 7f, SegmentLength / 2f), new Vector3(archX * 2f + 0.3f, 0.3f, 0.3f), archMaterials[0]);
            }

            public override void Randomize(System.Random random)
            {
                foreach (var (pyramid, side) in pyramids)
                {
                    bool present = Chance(random, 0.55);
                    pyramid.gameObject.SetActive(present);
                    if (!present)
                        continue;

                    float size = Range(random, 8f, 18f);
                    pyramid.localScale = new Vector3(size, size * Range(random, 0.55f, 0.8f), size);
                    pyramid.localPosition = new Vector3(side * Range(random, 26f, 60f), -0.02f, Range(random, 4f, SegmentLength - 4f));
                }

                foreach (var (palm, side) in palms)
                {
                    bool present = Chance(random, 0.6);
                    palm.SetActive(present);
                    if (present)
                        palm.Place(new Vector3(side * Range(random, RoadHalfWidth + 2.5f, RoadHalfWidth + 7f), 0f, Range(random, 3f, SegmentLength - 3f)),
                            Range(random, 5f, 8f), Range(random, 6f, 20f), Range(random, 0f, 360f), Range(random, 0f, 60f));
                }

                bool hasArch = Chance(random, 0.3);
                var material = Pick(random, archMaterials);
                foreach (var part in arch)
                {
                    part.gameObject.SetActive(hasArch);
                    Placeholder.SetMaterial(part, material);
                }
            }
        }
    }

    /// <summary>Palmeira low-poly: tronco inclinado em três partes e seis folhas.</summary>
    sealed class Palm
    {
        const int TrunkPieces = 3;
        const int LeafCount = 6;

        readonly Transform[] trunk = new Transform[TrunkPieces];
        readonly Transform[] leaves = new Transform[LeafCount];

        public Palm(Transform root, Material trunkMaterial, Material leafMaterial)
        {
            for (int i = 0; i < TrunkPieces; i++)
                trunk[i] = Placeholder.Cylinder("PalmTrunk", root, Vector3.zero, Vector3.one, trunkMaterial);
            for (int i = 0; i < LeafCount; i++)
                leaves[i] = Placeholder.Box("PalmLeaf", root, Vector3.zero, Vector3.one, leafMaterial);
        }

        public void SetActive(bool active)
        {
            foreach (var part in trunk)
                part.gameObject.SetActive(active);
            foreach (var part in leaves)
                part.gameObject.SetActive(active);
        }

        /// <param name="lean">Inclinação total do tronco, em graus.</param>
        /// <param name="leanYaw">Para que lado o tronco inclina, em graus.</param>
        /// <param name="leafYaw">Giro das folhas, em graus.</param>
        public void Place(Vector3 basePosition, float height, float lean, float leanYaw, float leafYaw)
        {
            float pieceLength = height / TrunkPieces;
            var current = basePosition;
            var heading = Quaternion.Euler(0, leanYaw, 0);
            for (int i = 0; i < TrunkPieces; i++)
            {
                var rotation = heading * Quaternion.Euler(lean * (i + 1f) / TrunkPieces, 0, 0);
                var up = rotation * Vector3.up;
                float radius = 0.32f - i * 0.05f;
                trunk[i].localPosition = current + up * (pieceLength / 2f);
                trunk[i].localRotation = rotation;
                trunk[i].localScale = new Vector3(radius, pieceLength / 2f + 0.05f, radius);
                current += up * pieceLength;
            }

            for (int k = 0; k < LeafCount; k++)
            {
                var yaw = Quaternion.Euler(0, leafYaw + k * 360f / LeafCount, 0);
                leaves[k].localPosition = current + yaw * new Vector3(0, -0.35f, 1.2f);
                leaves[k].localRotation = yaw * Quaternion.Euler(25f, 0, 0);
                leaves[k].localScale = new Vector3(0.5f, 0.06f, 2.6f);
            }
        }
    }
}
