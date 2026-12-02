using System.Collections.Generic;
using RetroRunner.Progression;
using UnityEngine;

namespace RetroRunner.World
{
    /// <summary>
    /// O carro na estrada, montado com a cor e as peças escolhidas (<see cref="CarLoadout"/>).
    /// Balança de leve, vibra mais em alta velocidade e solta fogo nos escapamentos durante o
    /// turbo. À noite acende os faróis (iluminam a estrada) e o neon de baixo brilha mais.
    ///
    /// Vaga para modelos definitivos: se existir um prefab em Resources/Cars/&lt;id do carro&gt;
    /// (ex.: Resources/Cars/spark.prefab), ele é usado no lugar do carro provisório.
    /// O prefab deve ter a frente apontando para +Z e o chão em Y = 0; materiais com "Paint"
    /// no nome recebem a cor escolhida; um filho chamado "FlameAnchor" marca onde sai o fogo.
    /// Com prefab, valem a cor, o neon de baixo e a luz dos faróis; as peças de Acessórios
    /// ainda são só do carro provisório (os encaixes serão definidos junto com a arte).
    /// </summary>
    public sealed class CarView : MonoBehaviour
    {
        public const string ModelFolder = "Cars/";
        public const string PaintMaterialTag = "Paint";
        public const string FlameAnchorName = "FlameAnchor";

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        static readonly Color Glass = new Color(0.05f, 0.08f, 0.15f);
        static readonly Color Trim = new Color(0.08f, 0.08f, 0.1f);
        static readonly Color Tire = new Color(0.05f, 0.05f, 0.06f);
        static readonly Color Metal = new Color(0.2f, 0.2f, 0.22f);
        static readonly Color Chrome = new Color(0.82f, 0.84f, 0.88f);
        static readonly Color Gold = new Color(0.85f, 0.66f, 0.2f);
        static readonly Color FlameColor = new Color(1f, 0.45f, 0.1f);

        const float HeadlightIntensity = 40f;
        const float HeadlightRange = 45f;

        sealed class Flame
        {
            public Transform transform;
            public Vector3 basePosition;
            public float size;
        }

        readonly List<(Renderer renderer, int materialIndex)> prefabPaintSlots = new List<(Renderer, int)>();
        readonly List<(Transform part, float shade)> paintedParts = new List<(Transform, float)>();
        readonly List<Flame> flames = new List<Flame>();
        readonly List<Light> headlights = new List<Light>();

        Transform model;
        Transform body;
        Light underglowLight;
        Material underglowMaterial;
        Color underglowColor;
        bool rainbow;
        MaterialPropertyBlock block;

        string shownCarId;
        CarLoadout shownLoadout;
        Color shownPaint;
        bool painted;
        float lights = 1f;
        float time;
        float pop;

        public string ShownCarId => shownCarId;

        /// <summary>Mostra o carro montado como pedido. Só remonta se o carro ou alguma peça mudou.</summary>
        public void Show(CarDefinition car, CarLoadout loadout)
        {
            if (car == null)
                return;

            loadout ??= CarLoadout.Stock(car);
            bool carChanged = car.Id != shownCarId;
            if (carChanged || !loadout.SamePartsAs(shownLoadout))
            {
                Rebuild(car, loadout);
                shownCarId = car.Id;
                painted = false;
                pop = carChanged ? 1f : Mathf.Max(pop, 0.6f);
            }
            shownLoadout = loadout.Clone();

            var paint = PaintColor.Of(loadout.Paint ?? CarCatalog.FindPaint(car.DefaultPaintId));
            if (!painted || paint != shownPaint)
            {
                ApplyPaint(paint);
                shownPaint = paint;
                painted = true;
            }
        }

        /// <summary>0 = dia (faróis apagados), 1 = noite.</summary>
        public void SetLights01(float value)
        {
            lights = Mathf.Clamp01(value);
            ApplyLights();
        }

        /// <param name="speed01">Velocidade normalizada (0 = parado, 1 = muito rápido).</param>
        public void Animate(float speed01, bool boosting, float deltaTime)
        {
            if (body == null)
                return;

            time += deltaTime;
            pop = Mathf.Max(0f, pop - deltaTime * 2.5f);

            float sway = Mathf.Sin(time * 0.6f);
            float vibration = Mathf.Lerp(0.003f, 0.025f, speed01) * (boosting ? 1.6f : 1f);
            float bump = (Mathf.PerlinNoise(time * 22f, 0.3f) - 0.5f) * 2f * vibration;
            float popWave = Mathf.Sin(pop * Mathf.PI);

            body.localPosition = new Vector3(0, bump + popWave * 0.18f, 0);
            body.localRotation = Quaternion.Euler(-speed01 * 1.2f, 0, -sway * 1.2f);
            model.localScale = Vector3.one * (1f + popWave * 0.05f);
            transform.localPosition = new Vector3(sway * 0.25f, 0, 0);

            float flicker = 0.6f + Mathf.PerlinNoise(time * 30f, 1.7f) * 0.8f;
            foreach (var flame in flames)
            {
                flame.transform.gameObject.SetActive(boosting);
                if (!boosting)
                    continue;
                flame.transform.localScale = new Vector3(flame.size, flame.size, 0.6f * flicker * flame.size / 0.16f);
                flame.transform.localPosition = flame.basePosition + new Vector3(0, 0, -0.3f * flicker * flame.size / 0.16f);
            }

            if (rainbow && underglowMaterial != null)
            {
                underglowColor = Color.HSVToRGB(Mathf.Repeat(time * 0.12f, 1f), 0.85f, 1f);
                Placeholder.SetColor(underglowMaterial, underglowColor * 2.5f);
                if (underglowLight != null)
                    underglowLight.color = underglowColor;
            }
        }

        void OnDestroy()
        {
            if (underglowMaterial != null)
                Destroy(underglowMaterial);
        }

        // ---------- Montagem ----------

        void Rebuild(CarDefinition car, CarLoadout loadout)
        {
            if (model != null)
                Destroy(model.gameObject);
            if (underglowMaterial != null)
                Destroy(underglowMaterial);

            prefabPaintSlots.Clear();
            paintedParts.Clear();
            flames.Clear();
            headlights.Clear();
            underglowLight = null;
            underglowMaterial = null;
            rainbow = false;

            model = new GameObject(car.Id).transform;
            model.SetParent(transform, false);
            body = new GameObject("Body").transform;
            body.SetParent(model, false);

            var prefab = Resources.Load<GameObject>(ModelFolder + car.Id);
            if (prefab != null)
                BuildFromPrefab(prefab, loadout);
            else
                BuildPlaceholder(car.Visual, loadout);

            ApplyLights();
        }

        void BuildPlaceholder(CarVisual v, CarLoadout loadout)
        {
            float half = v.length / 2f;
            float bottom = v.groundClearance;
            float top = bottom + v.bodyHeight;
            float cabinRear = v.cabinOffsetZ - v.cabinLength / 2f;
            float cabinFront = v.cabinOffsetZ + v.cabinLength / 2f;

            Painted(Placeholder.Box("Chassis", body, new Vector3(0, bottom + v.bodyHeight / 2f, 0), new Vector3(v.width, v.bodyHeight, v.length), Placeholder.Lit(Color.white), castShadows: true), 1f);
            Painted(Placeholder.Box("Cabin", body, new Vector3(0, top + v.cabinHeight / 2f, v.cabinOffsetZ), new Vector3(v.width * 0.84f, v.cabinHeight, v.cabinLength), Placeholder.Lit(Color.white), castShadows: true), 0.75f);
            Placeholder.Box("RearWindow", body, new Vector3(0, top + v.cabinHeight * 0.52f, cabinRear - 0.01f), new Vector3(v.width * 0.72f, v.cabinHeight * 0.72f, 0.02f), Placeholder.Lit(Glass));
            Placeholder.Box("Windshield", body, new Vector3(0, top + v.cabinHeight * 0.52f, cabinFront + 0.01f), new Vector3(v.width * 0.74f, v.cabinHeight * 0.76f, 0.02f), Placeholder.Lit(Glass));
            Placeholder.Box("Bumper", body, new Vector3(0, bottom + 0.07f, -half - 0.03f), new Vector3(v.width * 1.02f, 0.18f, 0.08f), Placeholder.Lit(Trim));
            Placeholder.Box("FrontBumper", body, new Vector3(0, bottom + 0.07f, half + 0.03f), new Vector3(v.width * 1.02f, 0.18f, 0.08f), Placeholder.Lit(Trim));

            var taillight = Placeholder.Glow(ColorOf(loadout[ItemSlot.Taillights], Color.red), 2.5f);
            foreach (float side in new[] { -1f, 1f })
                Placeholder.Box("Taillight", body, new Vector3(side * v.width * 0.36f, top - 0.12f, -half - 0.01f), new Vector3(v.width * 0.24f, 0.14f, 0.04f), taillight);

            BuildWheels(v, loadout[ItemSlot.Wheels]);
            BuildSpoiler(v, loadout[ItemSlot.Spoiler]);
            BuildHeadlights(v, loadout[ItemSlot.Headlights]);
            BuildGrille(v, loadout[ItemSlot.Grille]);
            BuildExhaust(v, loadout[ItemSlot.Exhaust]);
            BuildUnderglow(v.length, v.width, bottom, loadout[ItemSlot.Underglow]);
        }

        void BuildWheels(CarVisual v, ItemDefinition item)
        {
            float half = v.length / 2f;
            float wheelZ = half - v.wheelRadius * 1.55f;
            float d = v.wheelRadius * 2f;

            Material rim;
            float rimSize;
            Material center = null;
            switch (item.Id)
            {
                case "whitewall":
                    rim = Placeholder.Lit(new Color(0.92f, 0.92f, 0.9f));
                    rimSize = 0.8f;
                    center = Placeholder.Shiny(Chrome);
                    break;
                case "chrome":
                    rim = Placeholder.Shiny(Chrome);
                    rimSize = 0.72f;
                    center = Placeholder.Lit(Trim);
                    break;
                case "gold":
                    rim = Placeholder.Shiny(Gold);
                    rimSize = 0.72f;
                    center = Placeholder.Lit(Trim);
                    break;
                case "neon":
                    rim = Placeholder.Glow(ColorOf(item, Color.cyan), 2.4f);
                    rimSize = 0.76f;
                    center = Placeholder.Lit(Tire);
                    break;
                default:
                    rim = Placeholder.Lit(Metal);
                    rimSize = 0.5f;
                    break;
            }

            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -wheelZ, wheelZ })
                {
                    var position = new Vector3(side * (v.width / 2f - 0.06f), v.wheelRadius, z);
                    Wheel("Wheel", position, new Vector3(d, 0.075f, d), Placeholder.Lit(Tire), castShadows: true);
                    Wheel("Rim", position, new Vector3(d * rimSize, 0.08f, d * rimSize), rim);
                    if (center != null)
                        Wheel("Hub", position, new Vector3(d * 0.42f, 0.085f, d * 0.42f), center);
                }
            }
        }

        void Wheel(string name, Vector3 position, Vector3 scale, Material material, bool castShadows = false)
        {
            // As rodas ficam no modelo, não na carroceria: não balançam com ela.
            Placeholder.Cylinder(name, model, position, scale, material, castShadows).localRotation = Quaternion.Euler(0, 0, 90);
        }

        void BuildSpoiler(CarVisual v, ItemDefinition item)
        {
            float half = v.length / 2f;
            float top = v.groundClearance + v.bodyHeight;
            var trim = Placeholder.Lit(Trim);

            string style = item.Id;
            if (style == "stock")
                style = v.spoiler ? "wing" : "none";

            switch (style)
            {
                case "ducktail":
                {
                    var lip = Placeholder.Box("Ducktail", body, new Vector3(0, top + 0.05f, -half + 0.16f), new Vector3(v.width * 0.92f, 0.08f, 0.34f), Placeholder.Lit(Color.white), castShadows: true);
                    lip.localRotation = Quaternion.Euler(-14f, 0, 0);
                    Painted(lip, 0.9f);
                    break;
                }
                case "wing":
                    foreach (float side in new[] { -1f, 1f })
                        Placeholder.Box("SpoilerPost", body, new Vector3(side * v.width * 0.3f, top + 0.1f, -half + 0.3f), new Vector3(0.06f, 0.2f, 0.08f), trim);
                    Placeholder.Box("Spoiler", body, new Vector3(0, top + 0.22f, -half + 0.28f), new Vector3(v.width * 0.92f, 0.05f, 0.36f), trim, castShadows: true);
                    break;
                case "gt":
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Placeholder.Box("SpoilerPost", body, new Vector3(side * v.width * 0.28f, top + 0.22f, -half + 0.32f), new Vector3(0.07f, 0.44f, 0.1f), trim);
                        Placeholder.Box("EndPlate", body, new Vector3(side * v.width * 0.52f, top + 0.46f, -half + 0.3f), new Vector3(0.04f, 0.22f, 0.5f), trim);
                    }
                    Placeholder.Box("Spoiler", body, new Vector3(0, top + 0.46f, -half + 0.3f), new Vector3(v.width * 1.04f, 0.06f, 0.48f), trim, castShadows: true);
                    break;
            }
        }

        void BuildHeadlights(CarVisual v, ItemDefinition item)
        {
            float half = v.length / 2f;
            float top = v.groundClearance + v.bodyHeight;
            float w = v.width;
            var color = ColorOf(item, new Color(1f, 0.95f, 0.85f));
            var lamp = Placeholder.Glow(color, 2.2f);
            float y = top - 0.14f;
            float lampZ = half + 0.01f;

            switch (item.Id)
            {
                case "round":
                    foreach (float side in new[] { -1f, 1f })
                    {
                        foreach (float x in new[] { 0.27f, 0.4f })
                        {
                            Placeholder.Cylinder("Headlight", body, new Vector3(side * w * x, y, lampZ), new Vector3(0.17f, 0.02f, 0.17f), lamp)
                                .localRotation = Quaternion.Euler(90, 0, 0);
                        }
                    }
                    break;
                case "led":
                    Placeholder.Box("Headlight", body, new Vector3(0, top - 0.08f, lampZ), new Vector3(w * 0.88f, 0.05f, 0.04f), lamp);
                    break;
                case "xenon":
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var light = Placeholder.Box("Headlight", body, new Vector3(side * w * 0.34f, y + 0.02f, lampZ), new Vector3(w * 0.26f, 0.07f, 0.04f), lamp);
                        light.localRotation = Quaternion.Euler(0, 0, side * -8f);
                    }
                    break;
                case "popup":
                    // Faróis escamoteáveis: caixas da cor do carro levantadas sobre o capô.
                    y = top + 0.1f;
                    lampZ = half - 0.22f;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Painted(Placeholder.Box("PopupHousing", body, new Vector3(side * w * 0.3f, top + 0.08f, half - 0.4f), new Vector3(w * 0.24f, 0.16f, 0.34f), Placeholder.Lit(Color.white), castShadows: true), 0.85f);
                        Placeholder.Box("Headlight", body, new Vector3(side * w * 0.3f, y, lampZ), new Vector3(w * 0.2f, 0.1f, 0.03f), lamp);
                    }
                    break;
                default:
                    foreach (float side in new[] { -1f, 1f })
                        Placeholder.Box("Headlight", body, new Vector3(side * w * 0.34f, y, lampZ), new Vector3(w * 0.22f, 0.12f, 0.04f), lamp);
                    break;
            }

            foreach (float side in new[] { -1f, 1f })
                AddHeadlightBeam(new Vector3(side * w * 0.34f, y, lampZ + 0.05f), color);
        }

        void AddHeadlightBeam(Vector3 position, Color color)
        {
            var go = new GameObject("HeadlightBeam");
            go.transform.SetParent(body, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(9f, 0, 0);
            var light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.range = HeadlightRange;
            light.spotAngle = 62f;
            light.innerSpotAngle = 30f;
            light.shadows = LightShadows.None;
            headlights.Add(light);
        }

        void BuildGrille(CarVisual v, ItemDefinition item)
        {
            float half = v.length / 2f;
            float bottom = v.groundClearance;
            float w = v.width * 0.5f;
            float h = Mathf.Min(0.2f, v.bodyHeight * 0.32f);
            float y = bottom + 0.16f + h / 2f;
            float z = half + 0.01f;
            var dark = Placeholder.Lit(new Color(0.03f, 0.03f, 0.04f));

            Placeholder.Box("Grille", body, new Vector3(0, y, z), new Vector3(w, h, 0.03f), dark);
            z += 0.015f;

            switch (item.Id)
            {
                case "mesh":
                {
                    var cell = Placeholder.Lit(new Color(0.3f, 0.3f, 0.33f));
                    const int columns = 6;
                    const int rows = 2;
                    for (int r = 0; r < rows; r++)
                    {
                        for (int c = 0; c < columns; c++)
                        {
                            float x = (c + 0.5f) / columns * w - w / 2f + (r % 2 == 0 ? 0f : w / columns * 0.25f);
                            float cy = y - h / 2f + (r + 0.5f) / rows * h;
                            Placeholder.Box("GrilleCell", body, new Vector3(x, cy, z), new Vector3(w / columns * 0.55f, h / rows * 0.55f, 0.02f), cell);
                        }
                    }
                    break;
                }
                case "chrome":
                {
                    var chrome = Placeholder.Shiny(Chrome);
                    Frame(new Vector3(0, y, z), w, h, 0.035f, chrome);
                    for (int i = 1; i <= 2; i++)
                        Placeholder.Box("GrilleBar", body, new Vector3(0, y - h / 2f + i * h / 3f, z), new Vector3(w, 0.025f, 0.02f), chrome);
                    break;
                }
                case "neon":
                    Frame(new Vector3(0, y, z), w, h, 0.03f, Placeholder.Glow(ColorOf(item, Color.magenta), 2.6f));
                    break;
                default:
                {
                    var slat = Placeholder.Lit(Metal);
                    for (int i = 1; i <= 2; i++)
                        Placeholder.Box("GrilleBar", body, new Vector3(0, y - h / 2f + i * h / 3f, z), new Vector3(w * 0.94f, 0.02f, 0.02f), slat);
                    break;
                }
            }
        }

        void Frame(Vector3 center, float width, float height, float thickness, Material material)
        {
            Placeholder.Box("Frame", body, center + new Vector3(0, height / 2f, 0), new Vector3(width + thickness, thickness, 0.02f), material);
            Placeholder.Box("Frame", body, center - new Vector3(0, height / 2f, 0), new Vector3(width + thickness, thickness, 0.02f), material);
            Placeholder.Box("Frame", body, center + new Vector3(width / 2f, 0, 0), new Vector3(thickness, height, 0.02f), material);
            Placeholder.Box("Frame", body, center - new Vector3(width / 2f, 0, 0), new Vector3(thickness, height, 0.02f), material);
        }

        void BuildExhaust(CarVisual v, ItemDefinition item)
        {
            float half = v.length / 2f;
            float y = v.groundClearance + 0.04f;
            float w = v.width;

            float[] xs;
            float diameter = 0.14f;
            switch (item.Id)
            {
                case "dual":
                    xs = new[] { -w * 0.29f, w * 0.29f };
                    break;
                case "center":
                    xs = new[] { 0f };
                    diameter = 0.24f;
                    y += 0.03f;
                    break;
                case "quad":
                    xs = new[] { -w * 0.36f, -w * 0.25f, w * 0.25f, w * 0.36f };
                    diameter = 0.12f;
                    break;
                default:
                    xs = new[] { w * 0.29f };
                    break;
            }

            var metal = item.IsDefault ? Placeholder.Lit(Metal) : Placeholder.Shiny(Chrome);
            foreach (float x in xs)
            {
                Placeholder.Cylinder("Exhaust", body, new Vector3(x, y, -half - 0.03f), new Vector3(diameter, 0.08f, diameter), metal)
                    .localRotation = Quaternion.Euler(90, 0, 0);
                AddFlame(new Vector3(x, y, -half - 0.05f), diameter * 1.15f);
            }
        }

        void AddFlame(Vector3 basePosition, float size)
        {
            var flame = Placeholder.Box("Flame", body, basePosition, new Vector3(size, size, 0.6f), Placeholder.Glow(FlameColor, 4f));
            flame.gameObject.SetActive(false);
            flames.Add(new Flame { transform = flame, basePosition = basePosition, size = size });
        }

        void BuildUnderglow(float length, float width, float bottom, ItemDefinition item)
        {
            if (item.IsDefault)
                return;

            rainbow = item.Hex == null;
            underglowColor = rainbow ? Color.HSVToRGB(0.5f, 0.85f, 1f) : ColorOf(item, Color.cyan);
            underglowMaterial = Placeholder.CreateGlow(underglowColor * 2.5f);

            float y = Mathf.Max(0.05f, bottom - 0.03f);
            foreach (float side in new[] { -1f, 1f })
                Placeholder.Box("UnderglowStrip", body, new Vector3(side * (width / 2f - 0.12f), y, 0), new Vector3(0.06f, 0.04f, length * 0.78f), underglowMaterial);
            Placeholder.Box("UnderglowStrip", body, new Vector3(0, y, length * 0.4f), new Vector3(width * 0.7f, 0.04f, 0.06f), underglowMaterial);
            Placeholder.Box("UnderglowStrip", body, new Vector3(0, y, -length * 0.4f), new Vector3(width * 0.7f, 0.04f, 0.06f), underglowMaterial);

            var go = new GameObject("UnderglowLight");
            go.transform.SetParent(model, false);
            // Alta o bastante para iluminar o asfalto em volta (rente ao chão a luz só raspa).
            go.transform.localPosition = new Vector3(0, Mathf.Max(0.5f, bottom + 0.2f), 0);
            underglowLight = go.AddComponent<Light>();
            underglowLight.type = LightType.Point;
            underglowLight.color = underglowColor;
            underglowLight.range = Mathf.Max(length, 4f) * 1.4f;
            underglowLight.shadows = LightShadows.None;
        }

        void BuildFromPrefab(GameObject prefab, CarLoadout loadout)
        {
            var instance = Instantiate(prefab, body, false);
            instance.name = prefab.name;

            foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] != null && materials[i].name.Contains(PaintMaterialTag))
                        prefabPaintSlots.Add((renderer, i));
                }
            }

            // Medidas do modelo, para posicionar fogo e luzes.
            var renderers = instance.GetComponentsInChildren<Renderer>();
            var min = new Vector3(-0.9f, 0.3f, -2.2f);
            var max = new Vector3(0.9f, 1.3f, 2.2f);
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers)
                    bounds.Encapsulate(renderer.bounds);
                min = body.InverseTransformPoint(bounds.min);
                max = body.InverseTransformPoint(bounds.max);
            }

            var anchor = FindChild(instance.transform, FlameAnchorName);
            var flameBase = anchor != null
                ? body.InverseTransformPoint(anchor.position)
                : new Vector3((min.x + max.x) / 2f + (max.x - min.x) * 0.25f, min.y + 0.3f, min.z - 0.05f);
            AddFlame(flameBase, 0.16f);

            var headlightColor = ColorOf(loadout[ItemSlot.Headlights], new Color(1f, 0.95f, 0.85f));
            float width = max.x - min.x;
            float lampY = min.y + (max.y - min.y) * 0.35f;
            foreach (float side in new[] { -1f, 1f })
                AddHeadlightBeam(new Vector3((min.x + max.x) / 2f + side * width * 0.34f, lampY, max.z + 0.05f), headlightColor);

            BuildUnderglow(max.z - min.z, width, Mathf.Max(0.1f, min.y), loadout[ItemSlot.Underglow]);
        }

        // ---------- Cor e luzes ----------

        void Painted(Transform part, float shade) => paintedParts.Add((part, shade));

        void ApplyPaint(Color paint)
        {
            foreach (var (part, shade) in paintedParts)
                Placeholder.SetMaterial(part, Placeholder.Lit(Shade(paint, shade)));

            if (prefabPaintSlots.Count == 0)
                return;

            block ??= new MaterialPropertyBlock();
            foreach (var (renderer, index) in prefabPaintSlots)
            {
                renderer.GetPropertyBlock(block, index);
                block.SetColor(BaseColorId, paint);
                block.SetColor(ColorId, paint);
                renderer.SetPropertyBlock(block, index);
            }
        }

        void ApplyLights()
        {
            foreach (var light in headlights)
            {
                if (light == null)
                    continue;
                light.intensity = HeadlightIntensity * lights;
                light.enabled = lights > 0.05f;
            }

            if (underglowLight != null)
                underglowLight.intensity = Mathf.Lerp(5f, 14f, lights);
        }

        static Color ColorOf(ItemDefinition item, Color fallback)
            => item != null && item.Hex != null && ColorUtility.TryParseHtmlString(item.Hex, out var color) ? color : fallback;

        static Color Shade(Color color, float factor) => new Color(color.r * factor, color.g * factor, color.b * factor, 1f);

        static Transform FindChild(Transform root, string name)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                    return child;
            }
            return null;
        }
    }
}
