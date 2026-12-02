using System;
using RetroRunner.Driving;
using RetroRunner.Localization;
using RetroRunner.Progression;
using UnityEngine.UIElements;

namespace RetroRunner.UI
{
    /// <summary>
    /// Quatro barras comparando o carro com o melhor do catálogo: aceleração, máxima,
    /// cruzeiro e fôlego (quão devagar perde velocidade).
    /// </summary>
    public sealed class StatBars : VisualElement
    {
        static readonly string[] Keys = { UiText.StatAcceleration, UiText.StatTopSpeed, UiText.StatCruise, UiText.StatStamina };

        readonly Label[] labels = new Label[Keys.Length];
        readonly VisualElement[] fills = new VisualElement[Keys.Length];

        /// <param name="grid">true = 2 colunas (menu); false = uma barra por linha (tutorial).</param>
        public StatBars(bool grid)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("stats");
            if (grid)
                AddToClassList("stats--grid");

            for (int i = 0; i < Keys.Length; i++)
            {
                var row = UiFactory.Element(this, "stat");
                row.pickingMode = PickingMode.Ignore;
                labels[i] = UiFactory.Label(row, "", "stat-label");
                var track = UiFactory.Element(row, "stat-track");
                track.pickingMode = PickingMode.Ignore;
                fills[i] = UiFactory.Element(track, "stat-fill");
                fills[i].pickingMode = PickingMode.Ignore;
            }

            Localize();
        }

        public void Set(CarStats stats)
        {
            SetFill(0, stats.accelerationKmhPerSecond / CarCatalog.MaxAcceleration);
            SetFill(1, stats.topSpeedKmh / CarCatalog.MaxTopSpeed);
            SetFill(2, stats.cruiseSpeedKmh / CarCatalog.MaxCruise);
            SetFill(3, CarCatalog.MinDeceleration / Math.Max(stats.decelerationKmhPerSecond, 0.01));
        }

        public void Localize()
        {
            for (int i = 0; i < Keys.Length; i++)
                labels[i].text = Loc.Get(Keys[i]);
        }

        void SetFill(int index, double value01)
        {
            float percent = (float)(Math.Max(0.06, Math.Min(1, value01)) * 100);
            fills[index].style.width = Length.Percent(percent);
        }
    }
}
