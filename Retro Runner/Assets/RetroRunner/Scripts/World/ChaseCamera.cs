using UnityEngine;

namespace RetroRunner.World
{
    /// <summary>
    /// Câmera atrás do carro (como no rascunho). Com a velocidade, o campo de visão abre,
    /// a câmera recua um pouco e treme de leve.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class ChaseCamera : MonoBehaviour
    {
        static readonly Vector3 BaseOffset = new Vector3(0, 2.3f, -6.4f);
        static readonly Vector3 LookAtPoint = new Vector3(0, 1.1f, 7f);

        const float MinFov = 58f;
        const float MaxFov = 72f;
        const float BoostFov = 7f;

        Camera cam;
        float fov = MinFov;
        float time;

        void Awake()
        {
            cam = GetComponent<Camera>();
        }

        public void Animate(float speed01, bool boosting, float deltaTime)
        {
            time += deltaTime;

            float targetFov = Mathf.Lerp(MinFov, MaxFov, speed01) + (boosting ? BoostFov : 0f);
            fov = Mathf.Lerp(fov, targetFov, 1f - Mathf.Exp(-3f * deltaTime));
            cam.fieldOfView = fov;

            float shake = Mathf.Lerp(0f, 0.035f, speed01 * speed01) + (boosting ? 0.03f : 0f);
            var jitter = new Vector3(
                Mathf.PerlinNoise(time * 18f, 0f) - 0.5f,
                Mathf.PerlinNoise(0f, time * 18f) - 0.5f,
                0f) * (shake * 2f);

            var position = BaseOffset + new Vector3(0, 0, -speed01 * 0.7f) + jitter;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(LookAtPoint - position));
        }
    }
}
