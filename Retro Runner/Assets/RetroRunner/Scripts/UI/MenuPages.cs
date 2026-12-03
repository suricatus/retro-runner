using System.Collections.Generic;
using RetroRunner.Localization;
using RetroRunner.Progression;
using RetroRunner.World;
using UnityEngine.UIElements;

namespace RetroRunner.UI
{
    /// <summary>
    /// Uma aba do menu: a grade de cartões e o que escolher nela. O <see cref="MenuView"/>
    /// cuida do cabeçalho, das abas, dos detalhes e do botão de ação.
    /// </summary>
    abstract class MenuPage
    {
        protected readonly MenuView menu;
        protected readonly PlayerProgress progress;

        protected MenuPage(MenuView menu, PlayerProgress progress, VisualElement container)
        {
            this.menu = menu;
            this.progress = progress;
            Grid = UiFactory.Element(container, "grid");
        }

        public VisualElement Grid { get; }

        /// <summary>Chave do texto da aba.</summary>
        public abstract string TabKey { get; }

        /// <summary>Volta a seleção para o que está em uso (ao abrir o menu ou trocar de aba).</summary>
        public abstract void ResetSelection();

        /// <summary>Atualiza cartões, detalhes e botão de ação.</summary>
        public abstract void Refresh();

        public abstract void Localize();

        /// <summary>O que mostrar na tela com o item escolhido.</summary>
        public abstract MenuPreview BuildPreview();

        /// <summary>Usa o painel de detalhes e o botão de ação (as abas de compra).</summary>
        public virtual bool ShowsDetails => true;

        /// <summary>Chamado a cada quadro com a aba aberta.</summary>
        public virtual void Tick()
        {
        }

        /// <summary>Tudo como está em uso agora, visto do ângulo dado.</summary>
        protected MenuPreview Current(CameraView view)
        {
            var car = progress.SelectedCar;
            return new MenuPreview
            {
                car = car,
                loadout = progress.LoadoutFor(car),
                timeOfDay = progress.TimeOfDay,
                scenery = progress.SelectedScenery,
                view = view,
            };
        }

        protected string CarInUseText => Loc.Format(UiText.CarInUse, Loc.Get(progress.SelectedCar.NameKey));
    }

    /// <summary>Aba Carros: os 9 carros, com atributos.</summary>
    sealed class CarsPage : MenuPage
    {
        readonly List<(MenuCard card, CarDefinition car, CarSwatch swatch)> cards = new List<(MenuCard, CarDefinition, CarSwatch)>();
        string selectedId;

        public CarsPage(MenuView menu, PlayerProgress progress, VisualElement container) : base(menu, progress, container)
        {
            foreach (var car in CarCatalog.Cars)
            {
                var swatch = new CarSwatch();
                swatch.AddToClassList("card-swatch");
                string id = car.Id;
                cards.Add((menu.CreateCard(Grid, swatch, () => Select(id)), car, swatch));
            }
        }

        public override string TabKey => UiText.TabCars;

        public override void ResetSelection() => selectedId = progress.SelectedCar?.Id;

        public override void Localize()
        {
            foreach (var (card, car, _) in cards)
                card.name.text = Loc.Get(car.NameKey);
        }

        public override void Refresh()
        {
            var currentCar = progress.SelectedCar;
            foreach (var (card, car, swatch) in cards)
            {
                bool owned = progress.OwnsCar(car.Id);
                var paint = owned ? progress.PaintFor(car) : CarCatalog.FindPaint(car.DefaultPaintId);
                swatch.Set(car.Visual, PaintColor.Of(paint));
                menu.SetShopStatus(card, car == currentCar, owned, Loc.Get(UiText.Owned), car.Price, car.Id == selectedId);
            }

            var selected = Selected;
            var stats = selected.Stats;
            menu.ShowDetails(
                Loc.Get(selected.NameKey),
                Loc.Get(selected.ArchetypeKey) + " · " + Loc.Format(UiText.Tier, selected.Tier),
                Loc.Format(UiText.PointsPerKm, Loc.Number(stats.pointsPerKm)),
                stats);
            menu.SetShopAction(selected == currentCar, progress.OwnsCar(selected.Id), () => progress.SelectCar(selected.Id),
                selected.Price, () => progress.BuyCar(selected.Id));
        }

        public override MenuPreview BuildPreview()
        {
            var preview = Current(CameraView.ShowroomRear);
            var car = Selected;
            preview.car = car;
            preview.loadout = progress.OwnsCar(car.Id) ? progress.LoadoutFor(car) : CarLoadout.Stock(car);
            return preview;
        }

        CarDefinition Selected => CarCatalog.FindCar(selectedId) ?? progress.SelectedCar;

        void Select(string id)
        {
            selectedId = id;
            menu.SelectionChanged();
        }
    }

    /// <summary>Aba Cores: as 12 cores, aplicadas no carro em uso.</summary>
    sealed class PaintsPage : MenuPage
    {
        readonly List<(MenuCard card, PaintDefinition paint)> cards = new List<(MenuCard, PaintDefinition)>();
        string selectedId;

        public PaintsPage(MenuView menu, PlayerProgress progress, VisualElement container) : base(menu, progress, container)
        {
            foreach (var paint in CarCatalog.Paints)
            {
                var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                dot.AddToClassList("paint-dot");
                dot.style.backgroundColor = PaintColor.Of(paint);
                string id = paint.Id;
                cards.Add((menu.CreateCard(Grid, dot, () => Select(id)), paint));
            }
        }

        public override string TabKey => UiText.TabPaints;

        public override void ResetSelection() => selectedId = progress.SelectedPaint?.Id;

        public override void Localize()
        {
            foreach (var (card, paint) in cards)
                card.name.text = Loc.Get(paint.NameKey);
        }

        public override void Refresh()
        {
            var car = progress.SelectedCar;
            var currentPaint = progress.PaintFor(car);
            foreach (var (card, paint) in cards)
            {
                string unlockedText = paint.Id == car.DefaultPaintId ? Loc.Get(UiText.Factory) : Loc.Get(UiText.Owned);
                menu.SetShopStatus(card, paint == currentPaint, progress.CanUsePaint(car, paint), unlockedText, paint.Price, paint.Id == selectedId);
            }

            var selected = Selected;
            menu.ShowDetails(Loc.Get(selected.NameKey), CarInUseText, "");
            menu.SetShopAction(selected == currentPaint, progress.CanUsePaint(car, selected), () => progress.ApplyPaint(selected.Id),
                selected.Price, () => progress.BuyPaint(selected.Id));
        }

        public override MenuPreview BuildPreview()
        {
            var preview = Current(CameraView.ShowroomRear);
            preview.loadout = preview.loadout.WithPaint(Selected);
            return preview;
        }

        PaintDefinition Selected => CarCatalog.FindPaint(selectedId) ?? progress.SelectedPaint;

        void Select(string id)
        {
            selectedId = id;
            menu.SelectionChanged();
        }
    }

    /// <summary>
    /// Abas Luz e Acessórios: uma seção por vaga (neon de baixo, lanternas; aerofólio,
    /// faróis, rodas, grade, escapamento). As peças valem para o carro em uso.
    /// </summary>
    sealed class ItemsPage : MenuPage
    {
        readonly string tabKey;
        readonly ItemSlot[] slots;
        readonly List<(Label label, ItemSlot slot)> sections = new List<(Label, ItemSlot)>();
        readonly List<(MenuCard card, ItemDefinition item, ItemIcon icon)> cards = new List<(MenuCard, ItemDefinition, ItemIcon)>();
        string selectedKey;

        public ItemsPage(MenuView menu, PlayerProgress progress, VisualElement container, string tabKey, ItemSlot[] slots) : base(menu, progress, container)
        {
            this.tabKey = tabKey;
            this.slots = slots;

            foreach (var slot in slots)
            {
                sections.Add((menu.CreateSection(Grid), slot));
                foreach (var item in ItemCatalog.ForSlot(slot))
                {
                    var icon = new ItemIcon();
                    icon.AddToClassList("card-icon");
                    icon.SetItem(item);
                    string key = item.Key;
                    cards.Add((menu.CreateCard(Grid, icon, () => Select(key)), item, icon));
                }
            }
        }

        public override string TabKey => tabKey;

        public override void ResetSelection() => selectedKey = null;

        public override void Localize()
        {
            foreach (var (label, slot) in sections)
                label.text = Loc.Get(ItemCatalog.SlotNameKey(slot));
            foreach (var (card, item, _) in cards)
                card.name.text = Loc.Get(item.NameKey);
        }

        public override void Refresh()
        {
            var car = progress.SelectedCar;
            var body = PaintColor.Of(progress.SelectedPaint);
            var selected = Selected;
            foreach (var (card, item, icon) in cards)
            {
                icon.SetBodyColor(body);
                string unlockedText = item.IsDefault ? Loc.Get(UiText.Free) : Loc.Get(UiText.Owned);
                menu.SetShopStatus(card, progress.ItemFor(car, item.Slot) == item, progress.OwnsItem(item), unlockedText, item.Price, item == selected);
            }

            menu.ShowDetails(
                Loc.Get(selected.NameKey),
                Loc.Get(ItemCatalog.SlotNameKey(selected.Slot)) + " · " + CarInUseText,
                Loc.Get(UiText.NoteCosmetic));
            menu.SetShopAction(progress.IsInUse(selected), progress.OwnsItem(selected), () => progress.ApplyItem(selected.Key),
                selected.Price, () => progress.BuyItem(selected.Key));
        }

        public override MenuPreview BuildPreview()
        {
            var selected = Selected;
            var preview = Current(ViewFor(selected.Slot));
            preview.loadout = preview.loadout.With(selected);
            return preview;
        }

        /// <summary>O escolhido, ou a peça em uso na primeira vaga da aba.</summary>
        ItemDefinition Selected => ItemCatalog.Find(selectedKey) ?? progress.ItemFor(progress.SelectedCar, slots[0]);

        static CameraView ViewFor(ItemSlot slot)
        {
            switch (slot)
            {
                case ItemSlot.Headlights:
                case ItemSlot.Grille:
                    return CameraView.ShowroomFront;
                case ItemSlot.Wheels:
                    return CameraView.ShowroomSide;
                default:
                    return CameraView.ShowroomRear;
            }
        }

        void Select(string key)
        {
            selectedKey = key;
            menu.SelectionChanged();
        }
    }

    /// <summary>
    /// Aba Mundo: horário (grátis, troca quando quiser) e cenários (comprados, valem para
    /// todos os carros). Mostra a estrada com a câmera de jogo.
    /// </summary>
    sealed class WorldPage : MenuPage
    {
        readonly Label timeSection;
        readonly Label scenerySection;
        readonly List<(MenuCard card, TimeOfDayMode mode)> timeCards = new List<(MenuCard, TimeOfDayMode)>();
        readonly List<(MenuCard card, ItemDefinition item)> sceneryCards = new List<(MenuCard, ItemDefinition)>();

        TimeOfDayMode selectedTime;
        ItemDefinition selectedScenery;

        /// <summary>O último cartão clicado foi de horário (os detalhes mostram ele).</summary>
        bool timeFocused = true;

        public WorldPage(MenuView menu, PlayerProgress progress, VisualElement container) : base(menu, progress, container)
        {
            timeSection = menu.CreateSection(Grid);
            foreach (var mode in TimeOfDayModes.All)
            {
                var icon = new ItemIcon();
                icon.AddToClassList("card-icon");
                icon.SetTime(mode);
                var target = mode;
                timeCards.Add((menu.CreateCard(Grid, icon, () => SelectTime(target)), mode));
            }

            scenerySection = menu.CreateSection(Grid);
            foreach (var item in ItemCatalog.ForSlot(ItemSlot.Scenery))
            {
                var icon = new ItemIcon();
                icon.AddToClassList("card-icon");
                icon.SetItem(item);
                var target = item;
                sceneryCards.Add((menu.CreateCard(Grid, icon, () => SelectScenery(target)), item));
            }
        }

        public override string TabKey => UiText.TabWorld;

        public override void ResetSelection()
        {
            selectedTime = progress.TimeOfDay;
            selectedScenery = progress.SelectedScenery;
            timeFocused = true;
        }

        public override void Localize()
        {
            timeSection.text = Loc.Get(UiText.SectionTime);
            scenerySection.text = Loc.Get(ItemCatalog.SlotNameKey(ItemSlot.Scenery));
            foreach (var (card, mode) in timeCards)
                card.name.text = Loc.Get(TimeOfDayModes.NameKey(mode));
            foreach (var (card, item) in sceneryCards)
                card.name.text = Loc.Get(item.NameKey);
        }

        public override void Refresh()
        {
            selectedScenery ??= progress.SelectedScenery;

            foreach (var (card, mode) in timeCards)
                menu.SetShopStatus(card, progress.TimeOfDay == mode, true, Loc.Get(UiText.Free), 0, mode == selectedTime);

            foreach (var (card, item) in sceneryCards)
            {
                string unlockedText = item.IsDefault ? Loc.Get(UiText.Free) : Loc.Get(UiText.Owned);
                menu.SetShopStatus(card, progress.IsInUse(item), progress.OwnsItem(item), unlockedText, item.Price, item == selectedScenery);
            }

            if (timeFocused)
            {
                var mode = selectedTime;
                menu.ShowDetails(
                    Loc.Get(TimeOfDayModes.NameKey(mode)),
                    Loc.Get(UiText.SectionTime),
                    Loc.Get(mode == TimeOfDayMode.Auto ? UiText.NoteTimeAuto : UiText.NoteTimeFree));
                menu.SetShopAction(progress.TimeOfDay == mode, true, () => progress.SetTimeOfDay(mode), 0, null);
            }
            else
            {
                var item = selectedScenery;
                menu.ShowDetails(Loc.Get(item.NameKey), Loc.Get(ItemCatalog.SlotNameKey(ItemSlot.Scenery)), Loc.Get(UiText.NoteWorld));
                menu.SetShopAction(progress.IsInUse(item), progress.OwnsItem(item), () => progress.ApplyItem(item.Key),
                    item.Price, () => progress.BuyItem(item.Key));
            }
        }

        public override MenuPreview BuildPreview()
        {
            var preview = Current(CameraView.Drive);
            preview.timeOfDay = selectedTime;
            preview.scenery = selectedScenery ?? progress.SelectedScenery;
            return preview;
        }

        void SelectTime(TimeOfDayMode mode)
        {
            selectedTime = mode;
            timeFocused = true;
            menu.SelectionChanged();
        }

        void SelectScenery(ItemDefinition item)
        {
            selectedScenery = item;
            timeFocused = false;
            menu.SelectionChanged();
        }
    }
}
