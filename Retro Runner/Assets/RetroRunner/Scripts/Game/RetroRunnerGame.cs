using System.Text;
using RetroRunner.Audio;
using RetroRunner.Driving;
using RetroRunner.Localization;
using RetroRunner.Progression;
using RetroRunner.Typing;
using RetroRunner.UI;
using RetroRunner.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace RetroRunner.Game
{
    /// <summary>
    /// Liga tudo: teclas → ritmo → velocidade → pontos na carteira; estrada, cenário, horário,
    /// carro, câmera, som, janela, interface e save.
    ///
    /// A janela sempre abre no canto inferior direito, acima da barra de tarefas. Arrastar a
    /// tela do jogo (fora dos botões) move a janela.
    ///
    /// Teclas (com a janela do jogo em foco):
    ///   Esc  fecha o menu
    /// Só no Editor e em builds de desenvolvimento:
    ///   F4   mostra/esconde o painel de depuração
    ///   F5   troca o idioma
    ///   F6   +10.000 pontos
    /// </summary>
    public sealed class RetroRunnerGame : MonoBehaviour
    {
        /// <summary>Velocidade em que os efeitos (FOV, tremor, linhas) chegam ao máximo.</summary>
        const double FullEffectsSpeedKmh = 300;

        const float AutosaveIntervalSeconds = 30f;

        /// <summary>Depois de mudar uma opção, salva em até 2 s (o volume muda muitas vezes ao arrastar).</summary>
        const float SettingsSaveDelaySeconds = 2f;

        /// <summary>De quanto em quanto tempo o horário automático relê o relógio.</summary>
        const float ClockReadIntervalSeconds = 10f;
        const double DebugPointsGift = 10_000;

        readonly StringBuilder debug = new StringBuilder(512);

        IKeystrokeSource keystrokes;
        TypingRateMeter meter;
        SpeedModel model;

        SaveStore store;
        PlayerProgress progress;
        SaveSource saveSource;
        float nextAutosave;

        EndlessRoad road;
        SpeedStreaks streaks;
        CarView carView;
        ChaseCamera chaseCamera;
        WorldEnvironment environment;
        GameUI ui;
        GameAudio gameAudio;
        bool wasBoosting;

        // Opções de janela aplicadas por último (para só mexer na janela quando elas mudam).
        int appliedWindowScale = -1;
        bool appliedBorderless;
        bool appliedOnTop;

        // Visual do horário mostrado agora; vai até o alvo aos poucos (troca suave).
        readonly TimeLook look = new TimeLook();
        readonly TimeLook targetLook = new TimeLook();
        double localHour;
        float nextClockRead;

        /// <summary>Carro mostrado no tutorial, antes da escolha (o último com o mouse em cima).</summary>
        CarDefinition tutorialCar;

        /// <summary>O que o menu está mostrando (nulo = o que está em uso).</summary>
        MenuPreview menuPreview;

        public SpeedModel Model => model;
        public TypingRateMeter Meter => meter;
        public PlayerProgress Progress => progress;
        public GameUI UI => ui;
        public CarView CarView => carView;
        public EndlessRoad Road => road;
        public ChaseCamera ChaseCamera => chaseCamera;
        public TimeLook Look => look;
        public SaveStore Store => store;
        public GameAudio Audio => gameAudio;
        public bool HasGlobalCapture => keystrokes != null && keystrokes.IsGlobal;

        CarDefinition DrivenCar => progress.SelectedCar ?? tutorialCar;

        void Awake()
        {
            AppRuntimeSettings.Apply();

            LoadProgress();
            Loc.SetLanguage(progress.Language);

            keystrokes = CreateKeystrokeSource();
            meter = new TypingRateMeter();
            tutorialCar = CarCatalog.Starters[0];
            model = new SpeedModel(DrivenCar.Stats);

            SetupEnvironment();
            BuildWorld();
            gameAudio = GameAudio.Create(transform);
            ApplyVolumes();
            BuildUI();

            // Começa já no horário certo, sem transição.
            ReadClock();
            DayCycle.Evaluate(progress.TimeOfDay, localHour, look);
            UpdateWorldLook(0f);

            progress.Changed += OnProgressChanged;
            progress.SettingsChanged += OnSettingsChanged;
        }

        System.Collections.IEnumerator Start()
        {
            // O jogo sempre abre no canto inferior direito, acima da barra de tarefas. Repete
            // depois de meio segundo porque o Unity ainda pode ajustar a janela logo após abrir.
            yield return null;
            ApplyWindow(toPrimaryCorner: true);
            yield return new WaitForSecondsRealtime(0.5f);
            ApplyWindow(toPrimaryCorner: true);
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
            HandleKeys();
            HandleWindowDrag();

            int keys = keystrokes.ConsumeKeystrokes();
            meter.Tick(keys, dt);
            var step = model.Tick(meter.KeysPerSecond, dt);
            progress.AddEarnings(step.Km, step.Points, keys, model.SpeedKmh, dt);

            float speed01 = Mathf.Clamp01((float)(model.SpeedKmh / FullEffectsSpeedKmh));
            float meters = (float)(model.SpeedKmh / 3.6 * dt);
            bool boosting = model.IsBoosting;
            if (boosting && !wasBoosting)
            {
                progress.RecordBoost();
                gameAudio.PlayBoost();
            }
            wasBoosting = boosting;
            gameAudio.Tick(speed01, boosting, dt);

            road.Advance(meters);
            streaks.Animate(speed01, boosting, meters);
            carView.Animate(speed01, boosting, dt);
            chaseCamera.CoveredLeft01 = ui.MenuCoverage01;
            chaseCamera.View = menuPreview != null ? menuPreview.view : CameraView.Drive;
            chaseCamera.Animate(speed01, boosting, dt);
            UpdateWorldLook(dt);

            ui.Menu.Tick();
            ui.Hud.Show(new HudView.Data
            {
                speedKmh = model.SpeedKmh,
                maxSpeedKmh = model.MaxReachableSpeedKmh,
                points = progress.WalletPoints,
                boostCharge01 = model.BoostCharge01,
                boosting = boosting,
                boostTimeLeft01 = model.BoostTimeLeft01,
                globalCapture = keystrokes.IsGlobal,
                debugText = ui.Hud.DebugVisible ? BuildDebugText() : null,
            });

            if (progress.IsDirty && Time.unscaledTime >= nextAutosave)
                SaveNow();
        }

        void OnApplicationFocus(bool focused)
        {
            AppRuntimeSettings.SetFocused(focused);
            if (!focused)
                SaveIfDirty();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveIfDirty();
        }

        void OnApplicationQuit() => SaveIfDirty();

        void OnDestroy()
        {
            SaveIfDirty();
            if (progress != null)
            {
                progress.Changed -= OnProgressChanged;
                progress.SettingsChanged -= OnSettingsChanged;
            }
            keystrokes?.Dispose();
            keystrokes = null;
        }

        // ---------- Progresso e save ----------

        void LoadProgress()
        {
            store = new SaveStore(Application.persistentDataPath);
            progress = new PlayerProgress(store.Load(out saveSource));
            nextAutosave = Time.unscaledTime + AutosaveIntervalSeconds;
        }

        public void SaveNow()
        {
            if (store == null || progress == null)
                return;

            if (store.Save(progress.Data))
                progress.MarkSaved();
            nextAutosave = Time.unscaledTime + AutosaveIntervalSeconds;
        }

        void SaveIfDirty()
        {
            if (progress != null && progress.IsDirty)
                SaveNow();
        }

        void OnProgressChanged()
        {
            Loc.SetLanguage(progress.Language);

            var car = progress.SelectedCar;
            if (car != null && car.Id != model.Car.id)
                model.SetCar(car.Stats);

            if (progress.TutorialDone && ui.Tutorial.IsVisible)
            {
                ui.Tutorial.Hide();
                ui.Hud.SetVisible(true);
                ui.Hud.SetMenuButtonVisible(true);
            }

            UpdateCarView();
            UpdateScenery();

            // Compras e trocas são salvas na hora.
            SaveNow();
        }

        // ---------- Opções: janela e som ----------

        void OnSettingsChanged()
        {
            ApplyVolumes();
            if (progress.WindowScale != appliedWindowScale || progress.Borderless != appliedBorderless || progress.AlwaysOnTop != appliedOnTop)
                ApplyWindow(toPrimaryCorner: false);

            nextAutosave = Mathf.Min(nextAutosave, Time.unscaledTime + SettingsSaveDelaySeconds);
        }

        void ApplyVolumes()
            => gameAudio.SetVolumes(progress.Volume(VolumeChannel.Master), progress.Volume(VolumeChannel.Engine), progress.Volume(VolumeChannel.Effects));

        /// <param name="toPrimaryCorner">true ao abrir: canto do monitor principal. false: fica no canto onde está.</param>
        void ApplyWindow(bool toPrimaryCorner)
        {
            appliedWindowScale = progress.WindowScale;
            appliedBorderless = progress.Borderless;
            appliedOnTop = progress.AlwaysOnTop;
            if (DesktopWindow.IsSupported)
            {
                bool ok = DesktopWindow.Apply(appliedWindowScale, appliedBorderless, appliedOnTop, toPrimaryCorner);
                Debug.Log($"[RetroRunner] Janela {(ok ? "ajustada" : "NÃO ajustada")}: {DesktopWindow.LastResult}");
            }
        }

        /// <summary>Clicar e arrastar na tela do jogo (fora da interface) move a janela.</summary>
        void HandleWindowDrag()
        {
            if (!DesktopWindow.IsSupported)
                return;

            var mouse = Mouse.current;
            if (!DesktopWindow.IsDragging && mouse != null && mouse.leftButton.wasPressedThisFrame
                && !ui.IsPointerOverUI(mouse.position.ReadValue()))
                DesktopWindow.BeginDrag();

            DesktopWindow.UpdateDrag();
        }

        void QuitGame()
        {
            SaveIfDirty();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- Interface ----------

        void BuildUI()
        {
            EnsureEventSystem();
            ui = GameUI.Create(progress);
            ui.Hud.DebugVisible = Application.isEditor || Debug.isDebugBuild;

            ui.Menu.PreviewChanged += OnMenuPreview;
            ui.Menu.Clicked += gameAudio.PlayClick;
            ui.Menu.Purchased += gameAudio.PlayPurchase;
            ui.Menu.QuitRequested += QuitGame;
            ui.Hud.MenuClicked += gameAudio.PlayClick;
            ui.Tutorial.CarPreviewed += OnTutorialPreview;
            ui.Tutorial.CarChosen += OnFirstCarChosen;

            // No tutorial, só a escolha do carro aparece (o HUD volta depois).
            bool needsTutorial = !progress.TutorialDone;
            if (needsTutorial)
                ui.Tutorial.Show();
            ui.Hud.SetVisible(!needsTutorial);
            ui.Hud.SetMenuButtonVisible(!needsTutorial);
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
                return;

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            if (module.actionsAsset == null)
                module.AssignDefaultActions();
        }

        void OnTutorialPreview(CarDefinition car)
        {
            if (progress.TutorialDone)
                return;

            tutorialCar = car;
            model.SetCar(car.Stats);
            UpdateCarView();
        }

        void OnFirstCarChosen(CarDefinition car)
        {
            if (progress.ChooseFirstCar(car.Id))
                gameAudio.PlayPurchase();
        }

        void OnMenuPreview(MenuPreview preview)
        {
            menuPreview = preview;
            UpdateCarView();
            UpdateScenery();
        }

        void UpdateCarView()
        {
            CarDefinition car;
            CarLoadout loadout;
            if (menuPreview != null && menuPreview.car != null)
            {
                car = menuPreview.car;
                loadout = menuPreview.loadout;
            }
            else
            {
                car = DrivenCar;
                loadout = progress.SelectedCar != null ? progress.LoadoutFor(car) : CarLoadout.Stock(car);
            }

            carView.Show(car, loadout);
        }

        // ---------- Mundo ----------

        /// <summary>Remonta a estrada se o cenário (em uso ou mostrado no menu) mudou.</summary>
        void UpdateScenery()
        {
            var scenery = menuPreview?.scenery ?? progress.SelectedScenery;
            if (road.Style != null && road.Style.Id == scenery.Id)
                return;

            road.Build(SceneryStyle.Create(scenery.Id), System.Environment.TickCount);
        }

        /// <summary>Leva céu, luz, névoa e luzes da cidade e do carro em direção ao horário escolhido.</summary>
        void UpdateWorldLook(float dt)
        {
            if (Time.unscaledTime >= nextClockRead)
                ReadClock();

            var mode = menuPreview?.timeOfDay ?? progress.TimeOfDay;
            DayCycle.Evaluate(mode, localHour, targetLook);
            TimeLook.Blend(look, targetLook, 1f - Mathf.Exp(-2.5f * dt), look);

            environment.Apply(look, road.Style.Sky, chaseCamera.LookBack01);
            road.SetLights01(look.lights);
            carView.SetLights01(look.lights);
        }

        void ReadClock()
        {
            localHour = System.DateTime.Now.TimeOfDay.TotalHours;
            nextClockRead = Time.unscaledTime + ClockReadIntervalSeconds;
        }

        // ---------- Teclas e depuração ----------

        void HandleKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (keyboard.escapeKey.wasPressedThisFrame)
                ui.Menu.Close();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (keyboard.f4Key.wasPressedThisFrame)
                ui.Hud.DebugVisible = !ui.Hud.DebugVisible;
            if (keyboard.f5Key.wasPressedThisFrame)
                progress.SetLanguage(Loc.NextLanguage());
            if (keyboard.f6Key.wasPressedThisFrame)
                progress.AddPoints(DebugPointsGift);
#endif
        }

        string BuildDebugText()
        {
            var car = DrivenCar;
            debug.Clear();
            debug.Append("Carro: ").Append(Loc.Get(car.NameKey)).Append(" (").Append(Loc.Get(car.ArchetypeKey))
                .Append(", nível ").Append(car.Tier).Append(")   F4 esconde, F5 idioma, F6 +10.000 pts\n");
            debug.Append("Ritmo: ").Append(meter.KeysPerSecond.ToString("0.0")).Append(" teclas/s   alvo ")
                .Append(model.TargetSpeedKmh.ToString("0")).Append(" km/h   turbo ")
                .Append(model.IsBoosting ? "ATIVO" : (model.BoostCharge01 * 100).ToString("0") + "%").Append('\n');
            debug.Append("Sessão: ").Append(model.DistanceKm.ToString("0.00")).Append(" km, ")
                .Append(meter.TotalKeystrokes).Append(" teclas\n");
            debug.Append("Total: ").Append(Loc.Number(progress.LifetimePoints)).Append(" pts, ")
                .Append(progress.LifetimeKm.ToString("0.0")).Append(" km, recorde ")
                .Append(progress.BestSpeedKmh.ToString("0")).Append(" km/h   save: ").Append(saveSource).Append('\n');
            debug.Append("Mundo: ").Append(road.Style.Id).Append(", horário ").Append(TimeOfDayModes.ToId(menuPreview?.timeOfDay ?? progress.TimeOfDay))
                .Append(" (relógio ").Append(localHour.ToString("0.0")).Append(" h, luzes ").Append((look.lights * 100).ToString("0")).Append("%)\n");
            debug.Append("Captura: ").Append(keystrokes.IsGlobal ? "global (qualquer programa)" : "só com o jogo em foco");
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (keystrokes.IsGlobal)
                debug.Append(", hook renovado ").Append(WindowsGlobalKeystrokeSource.HookRenewals).Append('x');
#endif
            debug.Append("   FPS alvo ").Append(Application.targetFrameRate);
            return debug.ToString();
        }

        // ---------- Montagem ----------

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

        void SetupEnvironment()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
            }

            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 400f;
            if (!cam.TryGetComponent(out chaseCamera))
                chaseCamera = cam.gameObject.AddComponent<ChaseCamera>();

            environment = new GameObject("Environment").AddComponent<WorldEnvironment>();
            environment.Setup(cam);
        }

        void BuildWorld()
        {
            var worldRoot = new GameObject("World").transform;

            road = new GameObject("Road").AddComponent<EndlessRoad>();
            road.transform.SetParent(worldRoot, false);
            road.Build(SceneryStyle.Create(progress.SelectedScenery.Id));

            streaks = new GameObject("SpeedStreaks").AddComponent<SpeedStreaks>();
            streaks.transform.SetParent(worldRoot, false);
            streaks.Build();

            carView = new GameObject("Car").AddComponent<CarView>();
            carView.transform.SetParent(worldRoot, false);
            UpdateCarView();
        }
    }
}
