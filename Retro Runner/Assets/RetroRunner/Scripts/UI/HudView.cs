using System;
using RetroRunner.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace RetroRunner.UI
{
    /// <summary>
    /// HUD do rascunho: botão de menu no canto superior esquerdo; velocímetro no canto
    /// superior direito com os pontos logo abaixo e a barra de turbo.
    /// </summary>
    public sealed class HudView
    {
        public struct Data
        {
            public double speedKmh;
            public double maxSpeedKmh;
            public long points;
            public double boostCharge01;
            public bool boosting;
            public double boostTimeLeft01;
            public bool globalCapture;
            public string debugText;
        }

        static readonly Color SlowColor = new Color(0.2f, 0.9f, 1f);
        static readonly Color FastColor = new Color(1f, 0.25f, 0.7f);
        static readonly Color BoostColor = new Color(1f, 0.6f, 0.15f);

        readonly SpeedGauge gauge;
        readonly Label speedLabel;
        readonly Label unitLabel;
        readonly Label pointsLabel;
        readonly VisualElement boostFill;
        readonly Label boostLabel;
        readonly Label warningLabel;
        readonly Label debugLabel;
        readonly Button menuButton;

        bool debugEnabled;
        bool menuOpen;
        int shownSpeed = -1;
        long shownPoints = -1;
        float shownBoost = -1;

        public HudView(VisualElement parent)
        {
            Root = UiFactory.Element(parent, "layer");
            Root.pickingMode = PickingMode.Ignore;

            var gaugeBox = UiFactory.Element(Root, "gauge-box");
            gaugeBox.pickingMode = PickingMode.Ignore;
            gauge = new SpeedGauge();
            gaugeBox.Add(gauge);
            speedLabel = UiFactory.Label(gauge, "0", "gauge-speed", "shadow");
            unitLabel = UiFactory.Label(gauge, "", "gauge-unit");
            pointsLabel = UiFactory.Label(gaugeBox, "", "hud-points", "shadow");
            var boostTrack = UiFactory.Element(gaugeBox, "boost-track");
            boostTrack.pickingMode = PickingMode.Ignore;
            boostFill = UiFactory.Element(boostTrack, "boost-fill");
            boostFill.pickingMode = PickingMode.Ignore;
            boostLabel = UiFactory.Label(gaugeBox, "", "boost-label", "shadow");

            warningLabel = UiFactory.Label(Root, "", "hud-warning", "shadow");
            debugLabel = UiFactory.Label(Root, "", "hud-debug", "shadow");

            menuButton = UiFactory.Button(null, () => MenuClicked?.Invoke(), "menu-button");
            for (int i = 0; i < 3; i++)
                UiFactory.Element(menuButton, "menu-button__bar").pickingMode = PickingMode.Ignore;

            Localize();
        }

        public event Action MenuClicked;

        public VisualElement Root { get; }

        /// <summary>
        /// O botão do menu fica fora do HUD para poder ser posto acima do painel do menu
        /// (quem monta a tela decide onde).
        /// </summary>
        public Button MenuButton => menuButton;

        /// <summary>Painel de depuração ligado (fica escondido enquanto o menu está aberto).</summary>
        public bool DebugVisible
        {
            get => debugEnabled;
            set
            {
                debugEnabled = value;
                UpdateDebugVisibility();
            }
        }

        public void SetMenuOpen(bool open)
        {
            menuOpen = open;
            menuButton.EnableInClassList("menu-button--open", open);
            UpdateDebugVisibility();
        }

        /// <summary>Mostra ou esconde velocímetro, pontos e avisos (o botão de menu é à parte).</summary>
        public void SetVisible(bool visible) => UiFactory.SetVisible(Root, visible);

        public void SetMenuButtonVisible(bool visible) => UiFactory.SetVisible(menuButton, visible);

        public void Localize()
        {
            unitLabel.text = Loc.Get(UiText.Kmh);
            boostLabel.text = Loc.Get(UiText.Boost);
            warningLabel.text = Loc.Get(UiText.FocusOnly);
            shownPoints = -1;
        }

        public void Show(in Data data)
        {
            double max = data.maxSpeedKmh > 0 ? data.maxSpeedKmh : 1;
            float speed01 = Mathf.Clamp01((float)(data.speedKmh / max));
            gauge.SetValue(speed01, data.boosting ? BoostColor : Color.Lerp(SlowColor, FastColor, speed01));

            int speed = Mathf.RoundToInt((float)data.speedKmh);
            if (speed != shownSpeed)
            {
                shownSpeed = speed;
                speedLabel.text = speed.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            if (data.points != shownPoints)
            {
                shownPoints = data.points;
                pointsLabel.text = Loc.Number(data.points) + " " + Loc.Get(UiText.Points);
            }

            float boost = (float)(data.boosting ? data.boostTimeLeft01 : data.boostCharge01);
            if (Mathf.Abs(boost - shownBoost) > 0.002f)
            {
                shownBoost = boost;
                boostFill.style.width = Length.Percent(boost * 100f);
            }

            bool blinkOn = data.boosting && Mathf.Repeat(Time.unscaledTime, 0.5f) < 0.35f;
            boostLabel.style.visibility = blinkOn ? Visibility.Visible : Visibility.Hidden;

            UiFactory.SetVisible(warningLabel, !data.globalCapture);

            if (DebugVisible && data.debugText != null)
                UiFactory.SetText(debugLabel, data.debugText);
        }

        void UpdateDebugVisibility() => UiFactory.SetVisible(debugLabel, debugEnabled && !menuOpen);
    }
}
