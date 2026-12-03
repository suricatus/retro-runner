using RetroRunner.Localization;
using RetroRunner.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace RetroRunner.UI
{
    /// <summary>
    /// Monta a interface em UI Toolkit, por código: HUD, menu de personalização e tutorial.
    /// O visual fica em Resources/UI/GameUI.uss; os textos em Resources/Localization.
    /// </summary>
    public sealed class GameUI : MonoBehaviour
    {
        public const string StyleSheetPath = "UI/GameUI";
        public const string ThemePath = "UI/RetroRunnerTheme";

        PanelSettings panelSettings;

        public HudView Hud { get; private set; }
        public MenuView Menu { get; private set; }
        public TutorialView Tutorial { get; private set; }
        public VisualElement Root { get; private set; }

        /// <summary>Fração da largura da tela que o menu cobre (0 com o menu fechado).</summary>
        public float MenuCoverage01
        {
            get
            {
                float total = Root.worldBound.width;
                return Menu.IsOpen && total > 0 ? Menu.Root.worldBound.width / total : 0f;
            }
        }

        /// <summary>
        /// Há algo da interface (botão, menu, tutorial) sob o ponto da tela? Posição do Input
        /// System: origem no canto inferior esquerdo, em pixels.
        /// </summary>
        public bool IsPointerOverUI(Vector2 screenPosition)
        {
            var panel = Root?.panel;
            if (panel == null)
                return false;

            var flipped = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            return panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, flipped)) != null;
        }

        public static GameUI Create(PlayerProgress progress)
        {
            var go = new GameObject("GameUI");
            go.SetActive(false);
            var ui = go.AddComponent<GameUI>();
            var document = go.AddComponent<UIDocument>();
            ui.panelSettings = CreatePanelSettings();
            document.panelSettings = ui.panelSettings;
            go.SetActive(true);

            ui.Build(document.rootVisualElement, progress);
            return ui;
        }

        void Build(VisualElement root, PlayerProgress progress)
        {
            Root = root;
            var styleSheet = Resources.Load<StyleSheet>(StyleSheetPath);
            if (styleSheet != null)
                root.styleSheets.Add(styleSheet);
            else
                Debug.LogError($"[RetroRunner] Estilo da interface não encontrado em Resources/{StyleSheetPath}.uss");

            root.AddToClassList("rr-root");
            root.pickingMode = PickingMode.Ignore;

            Hud = new HudView(root);
            Menu = new MenuView(root, progress);
            root.Add(Hud.MenuButton); // acima do painel do menu
            Tutorial = new TutorialView(root);

            Hud.MenuClicked += Menu.Toggle;
            Menu.OpenChanged += Hud.SetMenuOpen;
            Loc.LanguageChanged += Localize;
        }

        void Localize()
        {
            Hud.Localize();
            Menu.Localize();
            Tutorial.Localize();
        }

        void OnDestroy()
        {
            Loc.LanguageChanged -= Localize;
            Menu?.Dispose();
            if (panelSettings != null)
                Destroy(panelSettings);
        }

        static PanelSettings CreatePanelSettings()
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.name = "RetroRunnerPanel";
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>(ThemePath);
            if (settings.themeStyleSheet == null)
                Debug.LogError($"[RetroRunner] Tema da interface não encontrado em Resources/{ThemePath}.tss");

            // Referência 640x360. "Expand" garante sempre pelo menos 640x360 de área útil, então
            // nada transborda em janelas estreitas ou altas (sobra espaço em vez de faltar).
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(640, 360);
            settings.screenMatchMode = PanelScreenMatchMode.Expand;
            settings.sortingOrder = 10;
            return settings;
        }
    }
}
