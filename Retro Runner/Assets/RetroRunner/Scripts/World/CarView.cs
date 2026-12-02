using System.Collections.Generic;
using RetroRunner.Progression;
using UnityEngine;

namespace RetroRunner.World
{
    /// <summary>
    /// O carro na estrada. Balança de leve, vibra mais em alta velocidade e solta fogo no
    /// escapamento durante o turbo.
    ///
    /// Vaga para modelos definitivos: se existir um prefab em Resources/Cars/&lt;id do carro&gt;
    /// (ex.: Resources/Cars/spark.prefab), ele é usado no lugar do carro provisório.
    /// O prefab deve ter a frente apontando para +Z e o chão em Y = 0; materiais com "Paint"
    /// no nome recebem a cor escolhida; um filho chamado "FlameAnchor" marca onde sai o fogo.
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

        readonly List<(Renderer renderer, int materialIndex)> prefabPaintSlots = new List<(Renderer, int)>();
        Transform model;
        Transform body;
        Transform chassis;
        Transform cabin;
        Transform flame;
        Vector3 flameBase;
        MaterialPropertyBlock block;

        string shownCarId;
        Color shownPaint;
        bool painted;
        float time;
        float pop;

        public string ShownCarId => shownCarId;

        /// <summary>Mostra o carro na cor dada. Só remonta se o carro mudou.</summary>
        public void Show(CarDefinition car, Color paint)
        {
            if (car == null)
                return;

            if (car.Id != shownCarId)
            {
                Rebuild(car);
                shownCarId = car.Id;
                painted = false;
                pop = 1f;
            }

            if (!painted || paint != shownPaint)
            {
                ApplyPaint(paint);
                shownPaint = paint;
                painted = true;
            }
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

            flame.gameObject.SetActive(boosting);
            if (boosting)
            {
                float flicker = 0.6f + Mathf.PerlinNoise(time * 30f, 1.7f) * 0.8f;
                flame.localScale = new Vector3(0.16f, 0.16f, 0.6f * flicker);
                flame.localPosition = flameBase + new Vector3(0, 0, -0.3f * flicker);
            }
        }

        void Rebuild(CarDefinition car)
        {
            if (model != null)
                Destroy(model.gameObject);

            prefabPaintSlots.Clear();
            chassis = null;
            cabin = null;

            model = new GameObject(car.Id).transform;
            model.SetParent(transform, false);
            body = new GameObject("Body").transform;
            body.SetParent(model, false);

            var prefab = Resources.Load<GameObject>(ModelFolder + car.Id);
            if (prefab != null)
                BuildFromPrefab(prefab);
            else
                BuildPlaceholder(car.Visual);

            flame = Placeholder.Box("Flame", body, flameBase, new Vector3(0.16f, 0.16f, 0.6f), Placeholder.Glow(new Color(1f, 0.45f, 0.1f), 4f));
            flame.gameObject.SetActive(false);
        }

        void BuildPlaceholder(CarVisual v)
        {
            float half = v.length / 2f;
            float bottom = v.groundClearance;
            float top = bottom + v.bodyHeight;
            float cabinRear = v.cabinOffsetZ - v.cabinLength / 2f;

            chassis = Placeholder.Box("Chassis", body, new Vector3(0, bottom + v.bodyHeight / 2f, 0), new Vector3(v.width, v.bodyHeight, v.length), Placeholder.Lit(Color.white), castShadows: true);
            cabin = Placeholder.Box("Cabin", body, new Vector3(0, top + v.cabinHeight / 2f, v.cabinOffsetZ), new Vector3(v.width * 0.84f, v.cabinHeight, v.cabinLength), Placeholder.Lit(Color.white), castShadows: true);
            Placeholder.Box("RearWindow", body, new Vector3(0, top + v.cabinHeight * 0.52f, cabinRear - 0.01f), new Vector3(v.width * 0.72f, v.cabinHeight * 0.72f, 0.02f), Placeholder.Lit(Glass));
            Placeholder.Box("Bumper", body, new Vector3(0, bottom + 0.07f, -half - 0.03f), new Vector3(v.width * 1.02f, 0.18f, 0.08f), Placeholder.Lit(Trim));

            var taillight = Placeholder.Glow(new Color(1f, 0.1f, 0.15f), 2.5f);
            float wheelZ = half - v.wheelRadius * 1.55f;
            foreach (float side in new[] { -1f, 1f })
            {
                Placeholder.Box("Taillight", body, new Vector3(side * v.width * 0.36f, top - 0.12f, -half - 0.01f), new Vector3(v.width * 0.24f, 0.14f, 0.04f), taillight);

                foreach (float z in new[] { -wheelZ, wheelZ })
                {
                    float diameter = v.wheelRadius * 2f;
                    var wheel = Placeholder.Cylinder("Wheel", model, new Vector3(side * (v.width / 2f - 0.06f), v.wheelRadius, z), new Vector3(diameter, 0.15f, diameter), Placeholder.Lit(Tire), castShadows: true);
                    wheel.localRotation = Quaternion.Euler(0, 0, 90);
                }

                if (v.spoiler)
                    Placeholder.Box("SpoilerPost", body, new Vector3(side * v.width * 0.3f, top + 0.1f, -half + 0.3f), new Vector3(0.06f, 0.2f, 0.08f), Placeholder.Lit(Trim));
            }

            if (v.spoiler)
                Placeholder.Box("Spoiler", body, new Vector3(0, top + 0.22f, -half + 0.28f), new Vector3(v.width * 0.92f, 0.05f, 0.36f), Placeholder.Lit(Trim), castShadows: true);

            float exhaustX = v.width * 0.29f;
            float exhaustY = bottom + 0.04f;
            Placeholder.Cylinder("Exhaust", body, new Vector3(exhaustX, exhaustY, -half - 0.03f), new Vector3(0.14f, 0.08f, 0.14f), Placeholder.Lit(Metal))
                .localRotation = Quaternion.Euler(90, 0, 0);
            flameBase = new Vector3(exhaustX, exhaustY, -half - 0.05f);
        }

        void BuildFromPrefab(GameObject prefab)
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

            var anchor = FindChild(instance.transform, FlameAnchorName);
            if (anchor != null)
            {
                flameBase = body.InverseTransformPoint(anchor.position);
                return;
            }

            // Sem marcador: atrás do carro, perto do chão, do lado direito.
            var renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                flameBase = new Vector3(0.5f, 0.3f, -2.2f);
                return;
            }

            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            var min = body.InverseTransformPoint(bounds.min);
            var max = body.InverseTransformPoint(bounds.max);
            flameBase = new Vector3((min.x + max.x) / 2f + (max.x - min.x) * 0.25f, min.y + 0.3f, min.z - 0.05f);
        }

        void ApplyPaint(Color paint)
        {
            if (chassis != null)
            {
                Placeholder.SetMaterial(chassis, Placeholder.Lit(paint));
                Placeholder.SetMaterial(cabin, Placeholder.Lit(Shade(paint, 0.75f)));
                return;
            }

            block ??= new MaterialPropertyBlock();
            foreach (var (renderer, index) in prefabPaintSlots)
            {
                renderer.GetPropertyBlock(block, index);
                block.SetColor(BaseColorId, paint);
                block.SetColor(ColorId, paint);
                renderer.SetPropertyBlock(block, index);
            }
        }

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
