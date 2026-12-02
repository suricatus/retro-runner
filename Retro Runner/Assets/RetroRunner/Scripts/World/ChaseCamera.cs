using UnityEngine;

namespace RetroRunner.World
{
    /// <summary>
    /// Câmera atrás do carro (como no rascunho). Com a velocidade, o campo de visão abre,
    /// a câmera recua um pouco e treme de leve. Com o menu aberto, desliza para o lado para
    /// o carro ficar no meio da área livre da tela.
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
        float sideShift;

        /// <summary>
        /// Fração da largura da tela coberta à esquerda (ex.: o menu). 0 = carro centralizado.
        /// </summary>
        public float CoveredLeft01 { get; set; }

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

            // Desloca câmera e alvo juntos (só translação): o carro vai para o centro da área
            // livre. Meia largura visível na distância do carro = d × tan(fov/2) × aspecto.
            float halfWidth = -BaseOffset.z * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * cam.aspect;
            float targetShift = Mathf.Clamp01(CoveredLeft01) * halfWidth;
            sideShift = Mathf.Lerp(sideShift, targetShift, 1f - Mathf.Exp(-6f * deltaTime));
            var shift = new Vector3(-sideShift, 0, 0);

            var position = BaseOffset + shift + new Vector3(0, 0, -speed01 * 0.7f) + jitter;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(LookAtPoint + shift - position));
        }
    }
}
