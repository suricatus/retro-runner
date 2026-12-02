using System;
using System.Collections.Generic;
using RetroRunner.Localization;
using RetroRunner.Progression;
using RetroRunner.World;
using UnityEngine.UIElements;

namespace RetroRunner.UI
{
    /// <summary>
    /// Primeira tela: "Escolha seu 1º carro!" com os três carros iniciais lado a lado.
    /// Passar o mouse num cartão mostra o carro na estrada, ao fundo.
    /// </summary>
    public sealed class TutorialView
    {
        sealed class Card
        {
            public CarDefinition car;
            public Label name;
            public Label archetype;
            public Label description;
            public StatBars stats;
            public Button choose;
        }

        readonly Label title;
        readonly Label subtitle;
        readonly Label privacy;
        readonly List<Card> cards = new List<Card>();

        public TutorialView(VisualElement parent)
        {
            Root = UiFactory.Element(parent, "layer", "tutorial", "hidden");

            title = UiFactory.Label(Root, "", "tutorial-title");
            subtitle = UiFactory.Label(Root, "", "tutorial-subtitle");

            var row = UiFactory.Element(Root, "tutorial-cards");
            foreach (var car in CarCatalog.Starters)
                cards.Add(CreateCard(row, car));

            privacy = UiFactory.Label(Root, "", "tutorial-privacy");
            Localize();
        }

        public VisualElement Root { get; }

        public bool IsVisible => UiFactory.IsVisible(Root);

        public event Action<CarDefinition> CarChosen;

        /// <summary>O mouse passou por um cartão.</summary>
        public event Action<CarDefinition> CarPreviewed;

        public void Show() => UiFactory.SetVisible(Root, true);

        public void Hide() => UiFactory.SetVisible(Root, false);

        public void Localize()
        {
            title.text = Loc.Get(UiText.TutorialTitle);
            subtitle.text = Loc.Get(UiText.TutorialSubtitle);
            privacy.text = Loc.Get(UiText.TutorialPrivacy);
            foreach (var card in cards)
            {
                card.name.text = Loc.Get(card.car.NameKey);
                card.archetype.text = Loc.Get(card.car.ArchetypeKey);
                card.description.text = Loc.Get(card.car.ArchetypeDescriptionKey);
                card.choose.text = Loc.Get(UiText.TutorialChoose);
                card.stats.Localize();
            }
        }

        Card CreateCard(VisualElement parent, CarDefinition car)
        {
            var root = UiFactory.Element(parent, "tutorial-card");
            var swatch = new CarSwatch();
            swatch.AddToClassList("tutorial-swatch");
            swatch.Set(car.Visual, PaintColor.Of(CarCatalog.FindPaint(car.DefaultPaintId)));
            root.Add(swatch);

            var card = new Card
            {
                car = car,
                name = UiFactory.Label(root, "", "tutorial-name"),
                archetype = UiFactory.Label(root, "", "tutorial-archetype"),
                description = UiFactory.Label(root, "", "tutorial-desc"),
                stats = new StatBars(grid: false),
            };
            card.stats.Set(car.Stats);
            root.Add(card.stats);
            card.choose = UiFactory.Button(root, () => CarChosen?.Invoke(car), "btn-buy", "tutorial-choose");

            root.RegisterCallback<PointerEnterEvent>(_ => CarPreviewed?.Invoke(car));
            return card;
        }
    }
}
