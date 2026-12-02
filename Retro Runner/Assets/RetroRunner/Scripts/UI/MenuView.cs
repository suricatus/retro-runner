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
    /// Painel de personalização à esquerda, aberto pelo botão de menu. Abas Carros e Cores
    /// numa grade de 3 colunas; embaixo, os detalhes do item escolhido e o botão de ação.
    ///
    /// Clicar num cartão mostra o item no carro da tela (<see cref="PreviewChanged"/>) sem
    /// comprar nada. Comprar pede um segundo clique para confirmar.
    /// </summary>
    public sealed class MenuView : IDisposable
    {
        enum Tab
        {
            Cars,
            Paints,
        }

        sealed class Card
        {
            public string id;
            public VisualElement root;
            public CarSwatch swatch;
            public VisualElement dot;
            public Label name;
            public Label status;
        }

        static readonly string[] StatusClasses = { "status--inuse", "status--owned", "status--price" };

        readonly PlayerProgress progress;

        readonly Label walletCaption;
        readonly Label walletValue;
        readonly Button languageButton;
        readonly Button carsTab;
        readonly Button paintsTab;
        readonly ScrollView scroll;
        readonly VisualElement carGrid;
        readonly VisualElement paintGrid;
        readonly Label detailsTitle;
        readonly Label detailsSub;
        readonly Label detailsNote;
        readonly StatBars detailsStats;
        readonly Button actionButton;

        readonly List<Card> carCards = new List<Card>();
        readonly List<Card> paintCards = new List<Card>();

        Tab tab = Tab.Cars;
        string selectedCarId;
        string selectedPaintId;
        bool confirming;
        Action action;
        long shownWallet = -1;

        public MenuView(VisualElement parent, PlayerProgress progress)
        {
            this.progress = progress;

            Root = UiFactory.Element(parent, "menu", "hidden");

            var header = UiFactory.Element(Root, "menu-header");
            var wallet = UiFactory.Element(header, "wallet");
            walletCaption = UiFactory.Label(wallet, "", "wallet-caption");
            walletValue = UiFactory.Label(wallet, "", "wallet-value");
            languageButton = UiFactory.Button(header, () => progress.SetLanguage(Loc.NextLanguage()), "btn-small");

            var tabs = UiFactory.Element(Root, "tabs");
            carsTab = UiFactory.Button(tabs, () => SetTab(Tab.Cars), "tab");
            paintsTab = UiFactory.Button(tabs, () => SetTab(Tab.Paints), "tab");

            scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Auto,
            };
            scroll.AddToClassList("grid-scroll");
            Root.Add(scroll);
            carGrid = UiFactory.Element(scroll, "grid");
            paintGrid = UiFactory.Element(scroll, "grid");

            foreach (var car in CarCatalog.Cars)
                carCards.Add(CreateCarCard(car));
            foreach (var paint in CarCatalog.Paints)
                paintCards.Add(CreatePaintCard(paint));

            var details = UiFactory.Element(Root, "details");
            var info = UiFactory.Element(details);
            detailsTitle = UiFactory.Label(info, "", "details-title");
            detailsSub = UiFactory.Label(info, "", "details-sub");
            detailsStats = new StatBars(grid: true);
            info.Add(detailsStats);
            detailsNote = UiFactory.Label(info, "", "details-note");
            actionButton = UiFactory.Button(details, () => action?.Invoke(), "btn-action");

            progress.Changed += OnProgressChanged;
            Localize();
        }

        public VisualElement Root { get; }

        public bool IsOpen => UiFactory.IsVisible(Root);

        /// <summary>Abriu ou fechou.</summary>
        public event Action<bool> OpenChanged;

        /// <summary>
        /// Carro e cor a mostrar enquanto o menu está aberto. (null, null) = voltar a mostrar
        /// o carro em uso.
        /// </summary>
        public event Action<CarDefinition, PaintDefinition> PreviewChanged;

        public void Toggle()
        {
            if (IsOpen)
                Close();
            else
                Open();
        }

        public void Open()
        {
            if (IsOpen || progress.SelectedCar == null)
                return;

            selectedCarId = progress.SelectedCar.Id;
            selectedPaintId = progress.SelectedPaint?.Id;
            confirming = false;
            UiFactory.SetVisible(Root, true);
            Refresh();
            RaisePreview();
            OpenChanged?.Invoke(true);
        }

        public void Close()
        {
            if (!IsOpen)
                return;

            confirming = false;
            UiFactory.SetVisible(Root, false);
            PreviewChanged?.Invoke(null, null);
            OpenChanged?.Invoke(false);
        }

        /// <summary>Chamado a cada quadro: atualiza o que depende da carteira.</summary>
        public void Tick()
        {
            if (IsOpen && progress.WalletPoints != shownWallet)
                Refresh();
        }

        public void Localize()
        {
            walletCaption.text = Loc.Get(UiText.Wallet);
            languageButton.text = Loc.Get(UiText.LanguageShort);
            carsTab.text = Loc.Get(UiText.TabCars);
            paintsTab.text = Loc.Get(UiText.TabPaints);
            for (int i = 0; i < carCards.Count; i++)
                carCards[i].name.text = Loc.Get(CarCatalog.Cars[i].NameKey);
            for (int i = 0; i < paintCards.Count; i++)
                paintCards[i].name.text = Loc.Get(CarCatalog.Paints[i].NameKey);
            detailsStats.Localize();
            shownWallet = -1;
            Refresh();
        }

        public void Dispose() => progress.Changed -= OnProgressChanged;

        void OnProgressChanged()
        {
            confirming = false;
            if (!IsOpen)
                return;

            // Depois de comprar ou trocar, o item escolhido continua o mesmo, agora "em uso".
            if (tab == Tab.Paints && progress.SelectedPaint != null && selectedPaintId == null)
                selectedPaintId = progress.SelectedPaint.Id;
            Refresh();
            RaisePreview();
        }

        void SetTab(Tab newTab)
        {
            if (tab == newTab)
                return;

            tab = newTab;
            confirming = false;
            if (tab == Tab.Paints)
                selectedPaintId = progress.SelectedPaint?.Id;
            else
                selectedCarId = progress.SelectedCar?.Id;
            scroll.scrollOffset = Vector2.zero;
            Refresh();
            RaisePreview();
        }

        void Select(string id)
        {
            if (tab == Tab.Cars)
                selectedCarId = id;
            else
                selectedPaintId = id;
            confirming = false;
            Refresh();
            RaisePreview();
        }

        void RaisePreview()
        {
            if (!IsOpen)
                return;

            if (tab == Tab.Cars)
            {
                var car = CarCatalog.FindCar(selectedCarId) ?? progress.SelectedCar;
                var paint = progress.OwnsCar(car.Id) ? progress.PaintFor(car) : CarCatalog.FindPaint(car.DefaultPaintId);
                PreviewChanged?.Invoke(car, paint);
            }
            else
            {
                var car = progress.SelectedCar;
                PreviewChanged?.Invoke(car, CarCatalog.FindPaint(selectedPaintId) ?? progress.PaintFor(car));
            }
        }

        void Refresh()
        {
            var currentCar = progress.SelectedCar;
            if (currentCar == null)
                return;

            shownWallet = progress.WalletPoints;
            walletValue.text = Loc.Number(shownWallet) + " " + Loc.Get(UiText.Points);

            bool carsTabActive = tab == Tab.Cars;
            carsTab.EnableInClassList("tab--active", carsTabActive);
            paintsTab.EnableInClassList("tab--active", !carsTabActive);
            UiFactory.SetVisible(carGrid, carsTabActive);
            UiFactory.SetVisible(paintGrid, !carsTabActive);

            if (carsTabActive)
                RefreshCars(currentCar);
            else
                RefreshPaints(currentCar);
        }

        void RefreshCars(CarDefinition currentCar)
        {
            foreach (var card in carCards)
            {
                var car = CarCatalog.FindCar(card.id);
                bool owned = progress.OwnsCar(car.Id);
                var paint = owned ? progress.PaintFor(car) : CarCatalog.FindPaint(car.DefaultPaintId);
                card.swatch.Set(car.Visual, PaintColor.Of(paint));

                if (car == currentCar)
                    SetStatus(card, Loc.Get(UiText.InUse), "status--inuse", locked: false);
                else if (owned)
                    SetStatus(card, Loc.Get(UiText.Owned), "status--owned", locked: false);
                else
                    SetStatus(card, Loc.Format(UiText.Price, Loc.Number(car.Price)), "status--price", !progress.CanAfford(car.Price));

                card.root.EnableInClassList("card--selected", card.id == selectedCarId);
            }

            var selected = CarCatalog.FindCar(selectedCarId) ?? currentCar;
            var stats = selected.Stats;
            detailsTitle.text = Loc.Get(selected.NameKey);
            detailsSub.text = Loc.Get(selected.ArchetypeKey) + " · " + Loc.Format(UiText.Tier, selected.Tier);
            detailsNote.text = Loc.Format(UiText.PointsPerKm, Loc.Number(stats.pointsPerKm));
            detailsStats.Set(stats);
            UiFactory.SetVisible(detailsStats, true);

            if (selected == currentCar)
                SetAction(Loc.Get(UiText.InUse), null, null);
            else if (progress.OwnsCar(selected.Id))
                SetAction(Loc.Get(UiText.Use), "btn-use", () => progress.SelectCar(selected.Id));
            else
                SetPurchaseAction(selected.Price, () => progress.BuyCar(selected.Id));
        }

        void RefreshPaints(CarDefinition currentCar)
        {
            var currentPaint = progress.PaintFor(currentCar);
            foreach (var card in paintCards)
            {
                var paint = CarCatalog.FindPaint(card.id);
                if (paint == currentPaint)
                    SetStatus(card, Loc.Get(UiText.InUse), "status--inuse", locked: false);
                else if (paint.Id == currentCar.DefaultPaintId)
                    SetStatus(card, Loc.Get(UiText.Factory), "status--owned", locked: false);
                else if (progress.OwnsPaint(paint.Id))
                    SetStatus(card, Loc.Get(UiText.Owned), "status--owned", locked: false);
                else
                    SetStatus(card, Loc.Format(UiText.Price, Loc.Number(paint.Price)), "status--price", !progress.CanAfford(paint.Price));

                card.root.EnableInClassList("card--selected", card.id == selectedPaintId);
            }

            var selected = CarCatalog.FindPaint(selectedPaintId) ?? currentPaint;
            detailsTitle.text = Loc.Get(selected.NameKey);
            detailsSub.text = Loc.Format(UiText.CarInUse, Loc.Get(currentCar.NameKey));
            detailsNote.text = "";
            UiFactory.SetVisible(detailsStats, false);

            if (selected == currentPaint)
                SetAction(Loc.Get(UiText.InUse), null, null);
            else if (progress.CanUsePaint(currentCar, selected))
                SetAction(Loc.Get(UiText.Use), "btn-use", () => progress.ApplyPaint(selected.Id));
            else
                SetPurchaseAction(selected.Price, () => progress.BuyPaint(selected.Id));
        }

        void SetPurchaseAction(long price, Func<PurchaseResult> buy)
        {
            if (!progress.CanAfford(price))
            {
                SetAction(Loc.Format(UiText.Missing, Loc.Number(progress.Missing(price))), null, null);
                return;
            }

            if (confirming)
            {
                SetAction(Loc.Get(UiText.Confirm), "btn-confirm", () =>
                {
                    confirming = false;
                    buy();
                    Refresh();
                });
                return;
            }

            SetAction(Loc.Format(UiText.Buy, Loc.Number(price)), "btn-buy", () =>
            {
                confirming = true;
                Refresh();
            });
        }

        /// <param name="onClick">null = botão desativado (só informa).</param>
        void SetAction(string text, string styleClass, Action onClick)
        {
            UiFactory.SetText(actionButton, text);
            actionButton.EnableInClassList("btn-buy", styleClass == "btn-buy");
            actionButton.EnableInClassList("btn-confirm", styleClass == "btn-confirm");
            actionButton.EnableInClassList("btn-use", styleClass == "btn-use");
            actionButton.SetEnabled(onClick != null);
            action = onClick;
        }

        static void SetStatus(Card card, string text, string styleClass, bool locked)
        {
            UiFactory.SetText(card.status, text);
            foreach (var name in StatusClasses)
                card.status.EnableInClassList(name, name == styleClass);
            card.root.EnableInClassList("card--locked", locked);
        }

        Card CreateCarCard(CarDefinition car)
        {
            var card = CreateCard(carGrid, car.Id);
            card.swatch = new CarSwatch();
            card.swatch.AddToClassList("card-swatch");
            card.root.Insert(0, card.swatch);
            return card;
        }

        Card CreatePaintCard(PaintDefinition paint)
        {
            var card = CreateCard(paintGrid, paint.Id);
            card.dot = new VisualElement { pickingMode = PickingMode.Ignore };
            card.dot.AddToClassList("paint-dot");
            card.dot.style.backgroundColor = PaintColor.Of(paint);
            card.root.Insert(0, card.dot);
            return card;
        }

        Card CreateCard(VisualElement grid, string id)
        {
            var card = new Card { id = id, root = UiFactory.Element(grid, "card") };
            card.name = UiFactory.Label(card.root, "", "card-name");
            card.status = UiFactory.Label(card.root, "", "card-status");
            card.root.RegisterCallback<ClickEvent>(_ => Select(id));
            return card;
        }
    }
}
