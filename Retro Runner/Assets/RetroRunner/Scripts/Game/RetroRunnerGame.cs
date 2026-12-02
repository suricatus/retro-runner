using System.Text;
using RetroRunner.Driving;
using RetroRunner.Typing;
using RetroRunner.UI;
using RetroRunner.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RetroRunner.Game
{
    /// <summary>
    /// Liga tudo no protótipo: teclas → ritmo → velocidade → estrada, carro, câmera e HUD.
    ///
    /// Teclas de teste (com a janela do jogo em foco):
    ///   F1 / F2 / F3  trocar entre Esportivo, Potente e Grande porte
    ///   F4            mostrar/esconder o painel de depuração
    /// </summary>
    public sealed class RetroRunnerGame : MonoBehaviour
    {
        /// <summary>Velocidade em que os efeitos (FOV, tremor, linhas) chegam ao máximo.</summary>
        const double FullEffectsSpeedKmh = 300;

        static readonly Color[] StarterPaints =
        {
            new Color(0.9f, 0.12f, 0.2f),  // Esportivo
            new Color(1f, 0.62f, 0.1f),    // Potente
            new Color(0.1f, 0.62f, 0.72f), // Grande porte
        };

        readonly CarStats[] starters = CarPresets.Starters;
        readonly StringBuilder debug = new StringBuilder(256);

        IKeystrokeSource keystrokes;
        TypingRateMeter meter;
        SpeedModel model;
        int carIndex;

        EndlessRoad road;
        SpeedStreaks streaks;
        PlaceholderCar car;
        ChaseCamera chaseCamera;
        Hud hud;

        public SpeedModel Model => model;
        public TypingRateMeter Meter => meter;
        public bool HasGlobalCapture => keystrokes != null && keystrokes.IsGlobal;

        void Awake()
        {
            AppRuntimeSettings.Apply();

            keystrokes = CreateKeystrokeSource();
            meter = new TypingRateMeter();
            model = new SpeedModel(starters[carIndex]);

            var palette = WorldPalette.Dusk;
            SetupEnvironment(palette);
            BuildWorld(palette);
        }

        void Update()
        {
            // Com "Recompile And Continue Playing", recompilar no meio do Play recarrega o domínio:
            // os campos voltam nulos e o hook é solto. Para aqui em vez de encher o console de erros.
            if (keystrokes == null)
            {
                enabled = false;
                Debug.LogWarning("[RetroRunner] Scripts recompilados durante o Play. Pare e aperte Play de novo.");
                return;
            }

            float dt = Time.deltaTime;
            HandleDebugKeys();

            meter.Tick(keystrokes.ConsumeKeystrokes(), dt);
            model.Tick(meter.KeysPerSecond, dt);

            float speed01 = Mathf.Clamp01((float)(model.SpeedKmh / FullEffectsSpeedKmh));
            float meters = (float)(model.SpeedKmh / 3.6 * dt);
            bool boosting = model.IsBoosting;

            road.Advance(meters);
            streaks.Animate(speed01, boosting, meters);
            car.Animate(speed01, boosting, dt);
            chaseCamera.Animate(speed01, boosting, dt);

            hud.Show(new Hud.Data
            {
                speedKmh = model.SpeedKmh,
                maxSpeedKmh = model.MaxReachableSpeedKmh,
                points = model.Points,
                boostCharge01 = model.BoostCharge01,
                boosting = boosting,
                boostTimeLeft01 = model.BoostTimeLeft01,
                globalCapture = keystrokes.IsGlobal,
                debugText = hud.DebugVisible ? BuildDebugText() : null,
            });
        }

        void OnApplicationFocus(bool focused) => AppRuntimeSettings.SetFocused(focused);

        void OnDestroy()
        {
            keystrokes?.Dispose();
            keystrokes = null;
        }

        static IKeystrokeSource CreateKeystrokeSource()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            var global = new WindowsGlobalKeystrokeSource();
            if (global.Start())
                return global;

            global.Dispose();
            Debug.LogWarning("[RetroRunner] Não foi possível instalar o hook de teclado global; contando teclas só com o jogo em foco.");
#endif
            var focused = new FocusedKeystrokeSource();
            focused.Start();
            return focused;
        }

        void SetCar(int index)
        {
            carIndex = (index + starters.Length) % starters.Length;
            model.SetCar(starters[carIndex]);
            car.SetPaint(StarterPaints[carIndex]);
        }

        void HandleDebugKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (keyboard.f1Key.wasPressedThisFrame) SetCar(0);
            if (keyboard.f2Key.wasPressedThisFrame) SetCar(1);
            if (keyboard.f3Key.wasPressedThisFrame) SetCar(2);
            if (keyboard.f4Key.wasPressedThisFrame) hud.DebugVisible = !hud.DebugVisible;
        }

        string BuildDebugText()
        {
            debug.Clear();
            debug.Append("Carro: ").Append(model.Car.displayName).Append("   (F1/F2/F3 troca, F4 esconde)\n");
            debug.Append("Ritmo: ").Append(meter.KeysPerSecond.ToString("0.0")).Append(" teclas/s   alvo ")
                .Append(model.TargetSpeedKmh.ToString("0")).Append(" km/h\n");
            debug.Append("Turbo: ").Append(model.IsBoosting ? "ATIVO" : (model.BoostCharge01 * 100).ToString("0") + "%").Append('\n');
            debug.Append("Distância: ").Append(model.DistanceKm.ToString("0.00")).Append(" km   teclas: ").Append(meter.TotalKeystrokes).Append('\n');
            debug.Append("Captura: ").Append(keystrokes.IsGlobal ? "global (qualquer programa)" : "só com o jogo em foco");
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (keystrokes.IsGlobal)
                debug.Append(", hook renovado ").Append(WindowsGlobalKeystrokeSource.HookRenewals).Append('x');
#endif
            debug.Append("   FPS alvo ").Append(Application.targetFrameRate);
            return debug.ToString();
        }

        void SetupEnvironment(WorldPalette palette)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = palette.sky;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 400f;
            if (!cam.TryGetComponent(out chaseCamera))
                chaseCamera = cam.gameObject.AddComponent<ChaseCamera>();

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = palette.ambient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = palette.sky;
            RenderSettings.fogStartDistance = palette.fogStart;
            RenderSettings.fogEndDistance = palette.fogEnd;

            Light sun = null;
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

            // Sol baixo, vindo de trás e da esquerda: ilumina a traseira do carro.
            sun.transform.rotation = Quaternion.Euler(22f, 35f, 0f);
            sun.color = palette.sun;
            sun.intensity = palette.sunIntensity;
            sun.shadows = LightShadows.Soft;
        }

        void BuildWorld(WorldPalette palette)
        {
            var worldRoot = new GameObject("World").transform;

            road = new GameObject("Road").AddComponent<EndlessRoad>();
            road.transform.SetParent(worldRoot, false);
            road.Build(palette);

            streaks = new GameObject("SpeedStreaks").AddComponent<SpeedStreaks>();
            streaks.transform.SetParent(worldRoot, false);
            streaks.Build();

            car = new GameObject("Car").AddComponent<PlaceholderCar>();
            car.transform.SetParent(worldRoot, false);
            car.Build(StarterPaints[carIndex]);

            hud = new GameObject("HUD").AddComponent<Hud>();
            hud.Build();
            hud.DebugVisible = Application.isEditor || Debug.isDebugBuild;
        }
    }
}
