using UnityEngine;
using UnityEngine.Rendering;

namespace RetroRunner.World
{
    /// <summary>
    /// Céu, sol, luz ambiente e névoa. Recebe a cada quadro o visual do horário
    /// (<see cref="TimeLook"/>) e o estilo de céu do cenário (<see cref="SkyStyle"/>).
    /// O céu é um skybox com o shader Resources/Shaders/RetroSky.
    /// </summary>
    public sealed class WorldEnvironment : MonoBehaviour
    {
        public const string SkyShaderPath = "Shaders/RetroSky";

        /// <summary>De onde vem a luz principal (de trás e da esquerda, para iluminar a traseira do carro).</summary>
        const float SunYaw = 35f;

        // Lua à esquerda, acima dos prédios.
        static readonly Vector3 MoonDirection = Direction(15f, -26f);

        static readonly int TopColorId = Shader.PropertyToID("_TopColor");
        static readonly int HorizonColorId = Shader.PropertyToID("_HorizonColor");
        static readonly int FogColorId = Shader.PropertyToID("_FogColor");
        static readonly int SunDirId = Shader.PropertyToID("_SunDir");
        static readonly int SunColorId = Shader.PropertyToID("_SunColor");
        static readonly int SunSizeId = Shader.PropertyToID("_SunSize");
        static readonly int SunStripesId = Shader.PropertyToID("_SunStripes");
        static readonly int MoonDirId = Shader.PropertyToID("_MoonDir");
        static readonly int MoonId = Shader.PropertyToID("_Moon");
        static readonly int StarsId = Shader.PropertyToID("_Stars");
        static readonly int MountainHeightId = Shader.PropertyToID("_MountainHeight");
        static readonly int MountainColorId = Shader.PropertyToID("_MountainColor");
        static readonly int MountainFarColorId = Shader.PropertyToID("_MountainFarColor");
        static readonly int MountainRimId = Shader.PropertyToID("_MountainRim");
        static readonly int MountainSidesId = Shader.PropertyToID("_MountainSides");

        Camera cam;
        Light sun;
        Material sky;

        public Light Sun => sun;

        public void Setup(Camera targetCamera)
        {
            cam = targetCamera;

            var shader = Resources.Load<Shader>(SkyShaderPath);
            if (shader != null && shader.isSupported)
            {
                sky = new Material(shader) { name = "RetroRunner Sky" };
                RenderSettings.skybox = sky;
                cam.clearFlags = CameraClearFlags.Skybox;
            }
            else
            {
                Debug.LogError($"[RetroRunner] Shader do céu não encontrado em Resources/{SkyShaderPath}; usando cor sólida.");
                RenderSettings.skybox = null;
                cam.clearFlags = CameraClearFlags.SolidColor;
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;

            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type == LightType.Directional)
                {
                    sun = light;
                    break;
                }
            }

            if (sun == null)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.shadows = LightShadows.Soft;
        }

        /// <param name="lookBack01">Quanto a câmera olha para trás (1 = de frente para o carro):
        /// fecha a névoa para esconder o começo da estrada.</param>
        public void Apply(TimeLook look, SkyStyle style, float lookBack01)
        {
            RenderSettings.ambientLight = look.ambient;
            RenderSettings.fogColor = look.fog;
            RenderSettings.fogStartDistance = Mathf.Lerp(look.fogStart, 14f, lookBack01);
            RenderSettings.fogEndDistance = Mathf.Lerp(look.fogEnd, 95f, lookBack01);
            cam.backgroundColor = look.fog;

            sun.color = look.sunLight;
            sun.intensity = look.sunIntensity;
            sun.transform.rotation = Quaternion.Euler(look.sunPitch, SunYaw, 0f);

            if (sky == null)
                return;

            sky.SetColor(TopColorId, look.skyTop);
            sky.SetColor(HorizonColorId, look.skyHorizon);
            sky.SetColor(FogColorId, look.fog);
            sky.SetVector(SunDirId, Direction(look.sunElevation, look.sunAzimuth));
            sky.SetColor(SunColorId, look.sunDisc);
            sky.SetFloat(SunSizeId, look.sunSize);
            sky.SetFloat(SunStripesId, style.sunStripes ? 1f : 0f);
            sky.SetVector(MoonDirId, MoonDirection);
            sky.SetFloat(MoonId, look.moon);
            sky.SetFloat(StarsId, look.stars);

            // Montanhas: a cor do cenário com a luz do horário; as de longe somem no horizonte.
            var lit = style.mountainColor * look.mountainLight;
            lit.a = 1f;
            sky.SetFloat(MountainHeightId, style.mountainHeight);
            sky.SetColor(MountainColorId, Color.Lerp(lit, look.fog, 0.3f));
            sky.SetColor(MountainFarColorId, Color.Lerp(lit, look.skyHorizon, 0.55f));
            sky.SetColor(MountainRimId, style.mountainRim * Mathf.Lerp(0.5f, 1f, look.lights));
            sky.SetVector(MountainSidesId, new Vector4(style.mountainLeft, style.mountainRight, 0, 0));
        }

        void OnDestroy()
        {
            if (sky != null)
            {
                if (RenderSettings.skybox == sky)
                    RenderSettings.skybox = null;
                Destroy(sky);
            }
        }

        /// <summary>Direção no céu: elevação e azimute em graus (azimute 0 = à frente, positivo = à direita).</summary>
        public static Vector3 Direction(float elevation, float azimuth)
        {
            float e = elevation * Mathf.Deg2Rad;
            float a = azimuth * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
        }
    }
}
