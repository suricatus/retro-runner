using System;
using System.Collections.Generic;
using RetroRunner.Driving;
using RetroRunner.Localization;
using RetroRunner.Progression;
using RetroRunner.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace RetroRunner.UI
{
    /// <summary>
    /// O que o menu quer mostrar na tela enquanto está aberto: carro montado, horário,
    /// cenário e ângulo da câmera. Pode ser algo ainda não comprado (só para ver).
    /// </summary>
    public sealed class MenuPreview
    {
        public CarDefinition car;
        public CarLoadout loadout;
        public TimeOfDayMode timeOfDay;
        public ItemDefinition scenery;
        public CameraView view;
    }

    /// <summary>
    /// Painel de personalização à esquerda, aberto pelo botão de menu. Abas numa grade de 3
    /// colunas, como no rascunho: Carros, Luz, Cores / Acessórios, Mundo, Opções. Cada aba é
    /// uma página (<see cref="MenuPage"/>); nas de compra, embaixo ficam os detalhes do item
    /// escolhido e o botão de ação.
    ///
    /// Clicar num cartão mostra o item na tela (<see cref="PreviewChanged"/>) sem comprar
    /// nada. Comprar pede um segundo clique para confirmar.
    /// </summary>
    public sealed class MenuView : IDisposable
    {
        static readonly string[] StatusClasses = { "status--inuse", "status--owned", "status--price" };

        readonly PlayerProgress progress;

        readonly Label walletCaption;
        readonly Label walletValue;
        readonly ScrollView scroll;
        readonly VisualElement details;
        readonly Label detailsTitle;
        readonly Label detailsSub;
        readonly Label detailsNote;
        readonly StatBars detailsStats;
        readonly Button actionButton;

        readonly List<MenuPage> pages = new List<MenuPage>();
        readonly List<Button> tabButtons = new List<Button>();

        MenuPage page;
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

            var tabs = UiFactory.Element(Root, "tabs");

            scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Auto,
            };
            scroll.AddToClassList("grid-scroll");
            Root.Add(scroll);

            pages.Add(new CarsPage(this, progress, scroll));
            pages.Add(new ItemsPage(this, progress, scroll, UiText.TabLights, ItemCatalog.LightSlots));
            pages.Add(new PaintsPage(this, progress, scroll));
            pages.Add(new ItemsPage(this, progress, scroll, UiText.TabParts, ItemCatalog.PartSlots));
            pages.Add(new WorldPage(this, progress, scroll));
            pages.Add(new OptionsPage(this, progress, scroll));
            foreach (var p in pages)
            {
                var target = p;
                tabButtons.Add(CreateButton(tabs, () => SetPage(target), "tab"));
            }
            page = pages[0];

            details = UiFactory.Element(Root, "details");
            var info = UiFactory.Element(details);
            detailsTitle = UiFactory.Label(info, "", "details-title");
            detailsSub = UiFactory.Label(info, "", "details-sub");
            detailsStats = new StatBars(grid: true);
            info.Add(detailsStats);
            detailsNote = UiFactory.Label(info, "", "details-note");
            actionButton = CreateButton(details, () => action?.Invoke(), "btn-action");

            progress.Changed += OnProgressChanged;
            progress.SettingsChanged += OnSettingsChanged;
            Localize();
        }

        public VisualElement Root { get; }

        public bool IsOpen => UiFactory.IsVisible(Root);

        /// <summary>Abriu ou fechou.</summary>
        public event Action<bool> OpenChanged;

        /// <summary>O que mostrar com o menu aberto. Nulo = voltar ao que está em uso.</summary>
        public event Action<MenuPreview> PreviewChanged;

        /// <summary>Um botão ou cartão foi clicado (para o som de clique).</summary>
        public event Action Clicked;

        /// <summary>Uma compra deu certo (para o som de compra).</summary>
        public event Action Purchased;

        /// <summary>O botão "Sair do jogo" foi apertado.</summary>
        public event Action QuitRequested;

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

            page.ResetSelection();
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
            PreviewChanged?.Invoke(null);
            OpenChanged?.Invoke(false);
        }

        /// <summary>Chamado a cada quadro: atualiza o que depende da carteira.</summary>
        public void Tick()
        {
            if (!IsOpen)
                return;

            if (progress.WalletPoints != shownWallet)
                Refresh();
            page.Tick();
        }

        public void Localize()
        {
            walletCaption.text = Loc.Get(UiText.Wallet);
            for (int i = 0; i < pages.Count; i++)
            {
                tabButtons[i].text = Loc.Get(pages[i].TabKey);
                pages[i].Localize();
            }
            detailsStats.Localize();
            shownWallet = -1;
            Refresh();
        }

        public void Dispose()
        {
            progress.Changed -= OnProgressChanged;
            progress.SettingsChanged -= OnSettingsChanged;
        }

        // ---------- Para as páginas ----------

        /// <summary>A página mudou a seleção: volta o botão ao normal, atualiza e mostra.</summary>
        internal void SelectionChanged()
        {
            confirming = false;
            Refresh();
            RaisePreview();
        }

        internal MenuCard CreateCard(VisualElement grid, VisualElement picture, Action onClick)
        {
            var card = new MenuCard { root = UiFactory.Element(grid, "card") };
            card.root.Add(picture);
            card.name = UiFactory.Label(card.root, "", "card-name");
            card.status = UiFactory.Label(card.root, "", "card-status");
            card.root.RegisterCallback<ClickEvent>(_ =>
            {
                Clicked?.Invoke();
                onClick();
            });
            return card;
        }

        /// <summary>Botão que não recebe foco do teclado e faz o som de clique.</summary>
        internal Button CreateButton(VisualElement parent, Action onClick, params string[] classes)
            => UiFactory.Button(parent, () =>
            {
                Clicked?.Invoke();
                onClick();
            }, classes);

        internal void RequestQuit() => QuitRequested?.Invoke();

        internal Label CreateSection(VisualElement grid) => UiFactory.Label(grid, "", "grid-section");

        internal void SetStatus(MenuCard card, string text, string styleClass, bool locked, bool selected)
        {
            UiFactory.SetText(card.status, text);
            foreach (var name in StatusClasses)
                card.status.EnableInClassList(name, name == styleClass);
            card.root.EnableInClassList("card--locked", locked);
            card.root.EnableInClassList("card--selected", selected);
        }

        /// <summary>Status padrão de um item à venda: em uso, liberado ou o preço.</summary>
        internal void SetShopStatus(MenuCard card, bool inUse, bool unlocked, string unlockedText, long price, bool selected)
        {
            if (inUse)
                SetStatus(card, Loc.Get(UiText.InUse), "status--inuse", false, selected);
            else if (unlocked)
                SetStatus(card, unlockedText, "status--owned", false, selected);
            else
                SetStatus(card, Loc.Format(UiText.Price, Loc.Number(price)), "status--price", !progress.CanAfford(price), selected);
        }

        /// <param name="stats">Atributos do carro (só na aba Carros); nulo esconde as barras.</param>
        internal void ShowDetails(string title, string sub, string note, CarStats stats = null)
        {
            detailsTitle.text = title;
            detailsSub.text = sub;
            detailsNote.text = note ?? "";
            if (stats != null)
                detailsStats.Set(stats);
            UiFactory.SetVisible(detailsStats, stats != null);
        }

        /// <summary>Botão de ação padrão: em uso (desativado), usar ou comprar.</summary>
        internal void SetShopAction(bool inUse, bool unlocked, Action use, long price, Func<PurchaseResult> buy)
        {
            if (inUse)
                SetAction(Loc.Get(UiText.InUse), null, null);
            else if (unlocked)
                SetAction(Loc.Get(UiText.Use), "btn-use", use);
            else
                SetPurchaseAction(price, buy);
        }

        // ---------- Interno ----------

        void OnProgressChanged()
        {
            confirming = false;
            if (!IsOpen)
                return;

            Refresh();
            RaisePreview();
        }

        void OnSettingsChanged()
        {
            if (IsOpen)
                page.Refresh();
        }

        void SetPage(MenuPage newPage)
        {
            if (page == newPage)
                return;

            page = newPage;
            page.ResetSelection();
            confirming = false;
            scroll.scrollOffset = Vector2.zero;
            Refresh();
            RaisePreview();
        }

        void RaisePreview()
        {
            if (IsOpen)
                PreviewChanged?.Invoke(page.BuildPreview());
        }

        void Refresh()
        {
            if (progress.SelectedCar == null)
                return;

            shownWallet = progress.WalletPoints;
            walletValue.text = Loc.Number(shownWallet) + " " + Loc.Get(UiText.Points);

            for (int i = 0; i < pages.Count; i++)
            {
                bool active = pages[i] == page;
                tabButtons[i].EnableInClassList("tab--active", active);
                UiFactory.SetVisible(pages[i].Grid, active);
            }
            UiFactory.SetVisible(details, page.ShowsDetails);

            page.Refresh();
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
                    if (buy() == PurchaseResult.Purchased)
                        Purchased?.Invoke();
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
    }

    /// <summary>Um cartão da grade: desenho, nome e status.</summary>
    sealed class MenuCard
    {
        public VisualElement root;
        public Label name;
        public Label status;
    }
}
