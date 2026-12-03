using System;
using System.Collections.Generic;
using RetroRunner.Localization;
using RetroRunner.Progression;
using RetroRunner.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace RetroRunner.UI
{
    /// <summary>
    /// Aba Opções: idioma; tamanho e jeito da janela; volumes; estatísticas; sair do jogo.
    /// Não usa o painel de detalhes: tudo vale na hora, sem botão de confirmar.
    /// </summary>
    sealed class OptionsPage : MenuPage
    {
        const float StatsRefreshSeconds = 1f;

        readonly List<(Label label, string key)> texts = new List<(Label, string)>();
        readonly List<(Button button, string language)> languageButtons = new List<(Button, string)>();
        readonly List<(Button button, int scale)> sizeButtons = new List<(Button, int)>();
        readonly List<(Slider slider, Label value, VolumeChannel channel)> volumes = new List<(Slider, Label, VolumeChannel)>();
        readonly List<(Label value, Func<string> read)> stats = new List<(Label, Func<string>)>();
        readonly Button onTopYes;
        readonly Button onTopNo;
        readonly Button borderlessYes;
        readonly Button borderlessNo;
        readonly Button quitButton;

        float nextStatsRefresh;

        public OptionsPage(MenuView menu, PlayerProgress progress, VisualElement container) : base(menu, progress, container)
        {
            Grid.AddToClassList("options");

            // Geral
            Section(UiText.SectionGeneral);
            var languageRow = Row(UiText.OptionLanguage);
            foreach (string language in Loc.Languages)
            {
                string target = language;
                languageButtons.Add((Choice(languageRow, () => progress.SetLanguage(target)), language));
            }

            // Janela
            Section(UiText.SectionWindow);
            var sizeRow = Row(UiText.OptionSize);
            foreach (int scale in GameSettings.WindowScales)
            {
                int target = scale;
                var button = Choice(sizeRow, () => progress.SetWindowScale(target));
                button.text = scale + "%";
                sizeButtons.Add((button, scale));
            }

            var onTopRow = Row(UiText.OptionOnTop);
            onTopYes = Choice(onTopRow, () => progress.SetAlwaysOnTop(true));
            onTopNo = Choice(onTopRow, () => progress.SetAlwaysOnTop(false));

            var borderlessRow = Row(UiText.OptionBorderless);
            borderlessYes = Choice(borderlessRow, () => progress.SetBorderless(true));
            borderlessNo = Choice(borderlessRow, () => progress.SetBorderless(false));

            Note(UiText.NoteDrag);
            if (Application.isEditor)
                Note(UiText.NoteEditorWindow);

            // Som
            Section(UiText.SectionSound);
            foreach (var channel in GameSettings.VolumeChannels)
                AddVolume(channel);

            // Estatísticas
            Section(UiText.SectionStats);
            AddStat(UiText.StatsDistance, () => Loc.Number(progress.LifetimeKm) + " km");
            AddStat(UiText.StatsPoints, () => Loc.Number(progress.LifetimePoints));
            AddStat(UiText.StatsKeys, () => Loc.Number(progress.LifetimeKeystrokes));
            AddStat(UiText.StatsBestSpeed, () => Loc.Number(progress.BestSpeedKmh) + " " + Loc.Get(UiText.Kmh));
            AddStat(UiText.StatsTime, () => FormatTime(progress.PlaySeconds));
            AddStat(UiText.StatsBoosts, () => Loc.Number(progress.BoostCount));
            AddStat(UiText.StatsCars, () => progress.OwnedCarCount + "/" + CarCatalog.Cars.Count);
            AddStat(UiText.StatsPaints, () => progress.OwnedPaintCount + "/" + CarCatalog.Paints.Count);
            AddStat(UiText.StatsParts, () => progress.OwnedItemCount(ItemCatalog.CarSlots) + "/" + PaidItems(ItemCatalog.CarSlots));
            AddStat(UiText.StatsSceneries, () => (progress.OwnedItemCount(SceneryOnly) + 1) + "/" + ItemCatalog.ForSlot(ItemSlot.Scenery).Count);

            quitButton = menu.CreateButton(Grid, menu.RequestQuit, "btn-quit");
        }

        static readonly ItemSlot[] SceneryOnly = { ItemSlot.Scenery };

        public override string TabKey => UiText.TabOptions;

        public override bool ShowsDetails => false;

        public override void ResetSelection()
        {
        }

        public override void Localize()
        {
            foreach (var (label, key) in texts)
                label.text = Loc.Get(key);

            foreach (var (button, language) in languageButtons)
                button.text = Loc.Table.TryGet(UiText.LanguageName, language, out var name) ? name : language;

            onTopYes.text = borderlessYes.text = Loc.Get(UiText.Yes);
            onTopNo.text = borderlessNo.text = Loc.Get(UiText.No);
            quitButton.text = Loc.Get(UiText.Quit);
            nextStatsRefresh = 0;
        }

        public override void Refresh()
        {
            foreach (var (button, language) in languageButtons)
                SetActive(button, language == Loc.Current);
            foreach (var (button, scale) in sizeButtons)
                SetActive(button, scale == progress.WindowScale);
            SetActive(onTopYes, progress.AlwaysOnTop);
            SetActive(onTopNo, !progress.AlwaysOnTop);
            SetActive(borderlessYes, progress.Borderless);
            SetActive(borderlessNo, !progress.Borderless);

            foreach (var (slider, value, channel) in volumes)
            {
                int volume = progress.Volume(channel);
                slider.SetValueWithoutNotify(volume);
                UiFactory.SetText(value, volume + "%");
            }

            RefreshStats();
        }

        public override void Tick()
        {
            if (Time.unscaledTime >= nextStatsRefresh)
                RefreshStats();
        }

        public override MenuPreview BuildPreview() => Current(CameraView.Drive);

        void RefreshStats()
        {
            nextStatsRefresh = Time.unscaledTime + StatsRefreshSeconds;
            foreach (var (value, read) in stats)
                UiFactory.SetText(value, read());
        }

        // ---------- Montagem ----------

        void Section(string key) => texts.Add((menu.CreateSection(Grid), key));

        void Note(string key) => texts.Add((UiFactory.Label(Grid, "", "options-note"), key));

        /// <summary>Linha com o nome da opção à esquerda; devolve onde ficam os botões.</summary>
        VisualElement Row(string key)
        {
            var row = UiFactory.Element(Grid, "option-row");
            texts.Add((UiFactory.Label(row, "", "option-label"), key));
            return UiFactory.Element(row, "segmented");
        }

        Button Choice(VisualElement parent, Action onClick)
            => menu.CreateButton(parent, onClick, "seg");

        void AddVolume(VolumeChannel channel)
        {
            var row = UiFactory.Element(Grid, "option-row");
            texts.Add((UiFactory.Label(row, "", "option-label", "option-label--volume"), GameSettings.VolumeNameKey(channel)));

            // Sem foco do teclado (as setas não mexem no volume enquanto a pessoa digita).
            var slider = new Slider(0, 100) { focusable = false };
            slider.AddToClassList("option-slider");
            slider.RegisterValueChangedCallback(e => progress.SetVolume(channel, Mathf.RoundToInt(e.newValue)));
            row.Add(slider);

            var value = UiFactory.Label(row, "", "option-value");
            volumes.Add((slider, value, channel));
        }

        void AddStat(string key, Func<string> read)
        {
            var row = UiFactory.Element(Grid, "info-row");
            texts.Add((UiFactory.Label(row, "", "info-label"), key));
            stats.Add((UiFactory.Label(row, "", "info-value"), read));
        }

        static void SetActive(Button button, bool active) => button.EnableInClassList("seg--active", active);

        static int PaidItems(ItemSlot[] slots)
        {
            int count = 0;
            foreach (var slot in slots)
            {
                foreach (var item in ItemCatalog.ForSlot(slot))
                {
                    if (!item.IsDefault)
                        count++;
                }
            }
            return count;
        }

        static string FormatTime(double seconds)
        {
            long minutes = (long)Math.Floor(Math.Max(0, seconds) / 60);
            return Loc.Format(UiText.StatsTimeValue, Loc.Number(minutes / 60), minutes % 60);
        }
    }
}
