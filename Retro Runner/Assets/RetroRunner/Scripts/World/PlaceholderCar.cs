using UnityEngine;

namespace RetroRunner.World
{
    /// <summary>
    /// Carro provisório feito de cubos. Balança de leve, vibra mais em alta velocidade e
    /// solta fogo no escapamento durante o turbo.
    /// </summary>
    public sealed class PlaceholderCar : MonoBehaviour
    {
        Transform body;
        Transform chassis;
        Transform cabin;
        Transform flame;
        float time;

        public void Build(Color paint)
        {
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);

            chassis = Placeholder.Box("Chassis", body, new Vector3(0, 0.55f, 0), new Vector3(1.9f, 0.5f, 4.3f), Placeholder.Lit(paint), castShadows: true);
            cabin = Placeholder.Box("Cabin", body, new Vector3(0, 1.0f, -0.35f), new Vector3(1.6f, 0.45f, 2.1f), Placeholder.Lit(paint * 0.75f), castShadows: true);
            Placeholder.Box("RearWindow", body, new Vector3(0, 1.0f, -1.41f), new Vector3(1.4f, 0.35f, 0.02f), Placeholder.Lit(new Color(0.05f, 0.08f, 0.15f)));
            Placeholder.Box("Bumper", body, new Vector3(0, 0.35f, -2.17f), new Vector3(1.95f, 0.18f, 0.08f), Placeholder.Lit(new Color(0.08f, 0.08f, 0.1f)));

            var taillight = Placeholder.Glow(new Color(1f, 0.1f, 0.15f), 2.5f);
            foreach (float side in new[] { -1f, 1f })
            {
                Placeholder.Box("Taillight", body, new Vector3(side * 0.68f, 0.68f, -2.16f), new Vector3(0.45f, 0.14f, 0.04f), taillight);

                foreach (float z in new[] { -1.4f, 1.45f })
                {
                    var wheel = Placeholder.Cylinder("Wheel", transform, new Vector3(side * 0.92f, 0.36f, z), new Vector3(0.72f, 0.16f, 0.72f), Placeholder.Lit(new Color(0.05f, 0.05f, 0.06f)), castShadows: true);
                    wheel.localRotation = Quaternion.Euler(0, 0, 90);
                }
            }

            Placeholder.Cylinder("Exhaust", body, new Vector3(0.55f, 0.32f, -2.2f), new Vector3(0.14f, 0.08f, 0.14f), Placeholder.Lit(new Color(0.2f, 0.2f, 0.22f)))
                .localRotation = Quaternion.Euler(90, 0, 0);
            flame = Placeholder.Box("Flame", body, new Vector3(0.55f, 0.32f, -2.55f), new Vector3(0.16f, 0.16f, 0.6f), Placeholder.Glow(new Color(1f, 0.45f, 0.1f), 4f));
            flame.gameObject.SetActive(false);
        }

        public void SetPaint(Color paint)
        {
            Placeholder.SetMaterial(chassis, Placeholder.Lit(paint));
            Placeholder.SetMaterial(cabin, Placeholder.Lit(paint * 0.75f));
        }

        /// <param name="speed01">Velocidade normalizada (0 = parado, 1 = muito rápido).</param>
        public void Animate(float speed01, bool boosting, float deltaTime)
        {
            time += deltaTime;

            float sway = Mathf.Sin(time * 0.6f);
            float vibration = Mathf.Lerp(0.003f, 0.025f, speed01) * (boosting ? 1.6f : 1f);
            float bump = (Mathf.PerlinNoise(time * 22f, 0.3f) - 0.5f) * 2f * vibration;

            body.localPosition = new Vector3(0, bump, 0);
            body.localRotation = Quaternion.Euler(-speed01 * 1.2f, 0, -sway * 1.2f);
            transform.localPosition = new Vector3(sway * 0.25f, 0, 0);

            flame.gameObject.SetActive(boosting);
            if (boosting)
            {
                float flicker = 0.6f + Mathf.PerlinNoise(time * 30f, 1.7f) * 0.8f;
                flame.localScale = new Vector3(0.16f, 0.16f, 0.6f * flicker);
                flame.localPosition = new Vector3(0.55f, 0.32f, -2.25f - 0.3f * flicker);
            }
        }
    }
}
