using UnityEngine;

namespace RetroRunner.World
{
    /// <summary>De onde a câmera olha o carro.</summary>
    public enum CameraView
    {
        /// <summary>Atrás do carro, como no rascunho (jogando).</summary>
        Drive,

        /// <summary>Vitrine do menu: três quartos de trás (cor, luz traseira, aerofólio, escapamento).</summary>
        ShowroomRear,

        /// <summary>Vitrine de lado (rodas).</summary>
        ShowroomSide,

        /// <summary>Vitrine de frente (faróis e grade).</summary>
        ShowroomFront,
    }

    /// <summary>
    /// Câmera do carro. Jogando, fica atrás: com a velocidade, o campo de visão abre, a câmera
    /// recua um pouco e treme de leve. Com o menu aberto, gira em volta do carro (vitrine) e
    /// desliza para o lado, para o carro ficar no meio da área livre da tela.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class ChaseCamera : MonoBehaviour
    {
        // Jogando
        const float DriveDistance = 6.4f;
        const float DriveHeight = 2.3f;
        static readonly Vector3 DriveLookAt = new Vector3(0, 1.1f, 7f);
        const float MinFov = 58f;
        const float MaxFov = 72f;
        const float BoostFov = 7f;

        // Vitrine
        const float ShowroomDistance = 11f;
        const float ShowroomHeight = 2.6f;
        static readonly Vector3 ShowroomLookAt = new Vector3(0, 0.75f, 0);
        const float ShowroomFov = 50f;

        Camera cam;
        float fov = MinFov;
        float time;
        float sideShift;
        float showroom01;
        float yaw;

        public CameraView View { get; set; }

        /// <summary>
        /// Fração da largura da tela coberta à esquerda (ex.: o menu). 0 = carro centralizado.
        /// </summary>
        public float CoveredLeft01 { get; set; }

        /// <summary>Quanto a câmera está virada para trás (1 = de frente para o carro).</summary>
        public float LookBack01 => Mathf.Clamp01(-Mathf.Cos(yaw * Mathf.Deg2Rad) * 1.4f);

        void Awake()
        {
            cam = GetComponent<Camera>();
        }

        public static float YawOf(CameraView view)
        {
            switch (view)
            {
                case CameraView.ShowroomRear: return 32f;
                case CameraView.ShowroomSide: return 80f;
                case CameraView.ShowroomFront: return 148f;
                default: return 0f;
            }
        }

        public void Animate(float speed01, bool boosting, float deltaTime)
        {
            time += deltaTime;

            float ease = 1f - Mathf.Exp(-3.5f * deltaTime);
            showroom01 = Mathf.Lerp(showroom01, View == CameraView.Drive ? 0f : 1f, ease);
            yaw = Mathf.Lerp(yaw, YawOf(View), ease);

            float driveFov = Mathf.Lerp(MinFov, MaxFov, speed01) + (boosting ? BoostFov : 0f);
            float targetFov = Mathf.Lerp(driveFov, ShowroomFov, showroom01);
            fov = Mathf.Lerp(fov, targetFov, 1f - Mathf.Exp(-3f * deltaTime));
            cam.fieldOfView = fov;

            float shake = (Mathf.Lerp(0f, 0.035f, speed01 * speed01) + (boosting ? 0.03f : 0f)) * (1f - showroom01);
            var jitter = new Vector3(
                Mathf.PerlinNoise(time * 18f, 0f) - 0.5f,
                Mathf.PerlinNoise(0f, time * 18f) - 0.5f,
                0f) * (shake * 2f);

            // Posição em volta do carro: distância, altura e giro vão da pose de jogo à vitrine.
            float distance = Mathf.Lerp(DriveDistance + speed01 * 0.7f, ShowroomDistance, showroom01);
            float height = Mathf.Lerp(DriveHeight, ShowroomHeight, showroom01);
            var orbit = Quaternion.Euler(0, yaw, 0);
            var position = orbit * new Vector3(0, height, -distance);
            var target = Vector3.Lerp(DriveLookAt, ShowroomLookAt, showroom01);
            var rotation = Quaternion.LookRotation(target - position);

            // Desloca câmera e alvo juntos, para a direita da tela, e o carro vai para o meio da
            // área livre. Meia largura visível na distância do carro = d × tan(fov/2) × aspecto.
            float halfWidth = distance * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * cam.aspect;
            float targetShift = Mathf.Clamp01(CoveredLeft01) * halfWidth;
            sideShift = Mathf.Lerp(sideShift, targetShift, 1f - Mathf.Exp(-6f * deltaTime));
            var shift = rotation * new Vector3(-sideShift, 0, 0);

            transform.SetPositionAndRotation(position + shift + jitter, rotation);
        }
    }
}
