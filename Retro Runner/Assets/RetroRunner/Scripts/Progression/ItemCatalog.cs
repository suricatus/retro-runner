using System;
using System.Collections.Generic;

namespace RetroRunner.Progression
{
    /// <summary>
    /// Onde cada item entra. As peças do carro valem por carro (cada carro lembra as suas);
    /// o cenário vale para o jogo todo.
    /// </summary>
    public enum ItemSlot
    {
        // Aba Luz
        Underglow,
        Taillights,

        // Aba Acessórios
        Spoiler,
        Headlights,
        Wheels,
        Grille,
        Exhaust,

        // Aba Mundo
        Scenery,
    }

    /// <summary>
    /// Um item comprável que não é carro nem cor. Só visual: nenhum muda a velocidade.
    /// O primeiro item de cada vaga é o padrão, grátis e sempre liberado.
    /// </summary>
    public sealed class ItemDefinition
    {
        public ItemDefinition(ItemSlot slot, string id, long price, string hex, bool isDefault)
        {
            Slot = slot;
            Id = id;
            Price = price;
            Hex = hex;
            IsDefault = isDefault;
            Key = ItemCatalog.SlotKey(slot) + "." + id;
        }

        public ItemSlot Slot { get; }
        public string Id { get; }
        public long Price { get; }

        /// <summary>Cor da luz ou do neon em sRGB (#RRGGBB). Nulo quando o item não tem cor própria.</summary>
        public string Hex { get; }

        /// <summary>Item que todo carro (ou o jogo) já tem sem comprar.</summary>
        public bool IsDefault { get; }

        /// <summary>Identificador único entre todas as vagas, ex.: "spoiler.wing". É o que vai para o save.</summary>
        public string Key { get; }

        public bool IsCarPart => Slot != ItemSlot.Scenery;

        public string NameKey => "item." + Key;
    }

    /// <summary>
    /// Todos os itens das abas Luz, Acessórios e Mundo. Preços provisórios, para ajustar
    /// jogando: um carro inicial rende uns 1.450 pontos por hora de digitação variada.
    /// </summary>
    public static class ItemCatalog
    {
        /// <summary>Vagas da aba Luz, na ordem do rascunho.</summary>
        public static readonly ItemSlot[] LightSlots = { ItemSlot.Underglow, ItemSlot.Taillights };

        /// <summary>Vagas da aba Acessórios, na ordem do rascunho.</summary>
        public static readonly ItemSlot[] PartSlots = { ItemSlot.Spoiler, ItemSlot.Headlights, ItemSlot.Wheels, ItemSlot.Grille, ItemSlot.Exhaust };

        /// <summary>Todas as vagas que ficam no carro.</summary>
        public static readonly ItemSlot[] CarSlots =
        {
            ItemSlot.Underglow, ItemSlot.Taillights,
            ItemSlot.Spoiler, ItemSlot.Headlights, ItemSlot.Wheels, ItemSlot.Grille, ItemSlot.Exhaust,
        };

        public static readonly int SlotCount = Enum.GetValues(typeof(ItemSlot)).Length;

        static readonly ItemDefinition[] items =
        {
            Default(ItemSlot.Underglow, "none"),
            Item(ItemSlot.Underglow, "cyan", 3_000, "#1AE6FF"),
            Item(ItemSlot.Underglow, "pink", 3_000, "#FF2EB4"),
            Item(ItemSlot.Underglow, "purple", 3_500, "#9A3DFF"),
            Item(ItemSlot.Underglow, "green", 3_500, "#3DFF6E"),
            Item(ItemSlot.Underglow, "red", 3_500, "#FF2B3A"),
            Item(ItemSlot.Underglow, "white", 4_000, "#F2F4FF"),
            Item(ItemSlot.Underglow, "rainbow", 12_000, null), // troca de cor sozinho

            Default(ItemSlot.Taillights, "red", "#FF1A26"),
            Item(ItemSlot.Taillights, "amber", 1_500, "#FF8A1A"),
            Item(ItemSlot.Taillights, "pink", 2_000, "#FF2EB4"),
            Item(ItemSlot.Taillights, "purple", 2_000, "#9A3DFF"),
            Item(ItemSlot.Taillights, "cyan", 2_500, "#1AE6FF"),
            Item(ItemSlot.Taillights, "green", 2_500, "#3DFF6E"),

            Default(ItemSlot.Spoiler, "stock"),
            Item(ItemSlot.Spoiler, "ducktail", 2_000),
            Item(ItemSlot.Spoiler, "wing", 4_000),
            Item(ItemSlot.Spoiler, "gt", 8_000),

            Default(ItemSlot.Headlights, "stock", "#FFF1D6"),
            Item(ItemSlot.Headlights, "round", 2_000, "#FFE2A8"),
            Item(ItemSlot.Headlights, "led", 3_000, "#EAF4FF"),
            Item(ItemSlot.Headlights, "xenon", 4_000, "#9EC2FF"),
            Item(ItemSlot.Headlights, "popup", 6_000, "#FFF1D6"),

            Default(ItemSlot.Wheels, "stock"),
            Item(ItemSlot.Wheels, "whitewall", 2_500),
            Item(ItemSlot.Wheels, "chrome", 4_000),
            Item(ItemSlot.Wheels, "gold", 6_000),
            Item(ItemSlot.Wheels, "neon", 9_000, "#1AE6FF"),

            Default(ItemSlot.Grille, "stock"),
            Item(ItemSlot.Grille, "mesh", 1_500),
            Item(ItemSlot.Grille, "chrome", 3_000),
            Item(ItemSlot.Grille, "neon", 5_000, "#FF2EB4"),

            Default(ItemSlot.Exhaust, "stock"),
            Item(ItemSlot.Exhaust, "dual", 2_000),
            Item(ItemSlot.Exhaust, "center", 3_000),
            Item(ItemSlot.Exhaust, "quad", 5_000),

            Default(ItemSlot.Scenery, "city"),
            Item(ItemSlot.Scenery, "forest", 15_000),
            Item(ItemSlot.Scenery, "coast", 20_000),
            Item(ItemSlot.Scenery, "desert", 25_000),
            Item(ItemSlot.Scenery, "neon", 40_000),
        };

        static readonly ItemDefinition[][] bySlot = GroupBySlot();
        static readonly Dictionary<string, ItemDefinition> byKey = IndexByKey();

        public static IReadOnlyList<ItemDefinition> Items => items;

        /// <summary>Itens de uma vaga; o primeiro é o padrão.</summary>
        public static IReadOnlyList<ItemDefinition> ForSlot(ItemSlot slot) => bySlot[(int)slot];

        public static ItemDefinition DefaultFor(ItemSlot slot) => bySlot[(int)slot][0];

        /// <summary>Procura pela chave completa, ex.: "spoiler.wing".</summary>
        public static ItemDefinition Find(string key)
        {
            if (string.IsNullOrEmpty(key))
                return null;
            return byKey.TryGetValue(key, out var item) ? item : null;
        }

        public static ItemDefinition Find(ItemSlot slot, string id) => string.IsNullOrEmpty(id) ? null : Find(SlotKey(slot) + "." + id);

        public static string SlotKey(ItemSlot slot)
        {
            switch (slot)
            {
                case ItemSlot.Underglow: return "underglow";
                case ItemSlot.Taillights: return "taillights";
                case ItemSlot.Spoiler: return "spoiler";
                case ItemSlot.Headlights: return "headlights";
                case ItemSlot.Wheels: return "wheels";
                case ItemSlot.Grille: return "grille";
                case ItemSlot.Exhaust: return "exhaust";
                case ItemSlot.Scenery: return "scenery";
                default: throw new ArgumentOutOfRangeException(nameof(slot), slot, null);
            }
        }

        /// <summary>Nome da vaga na interface, ex.: "slot.spoiler" = "Aerofólio".</summary>
        public static string SlotNameKey(ItemSlot slot) => "slot." + SlotKey(slot);

        static ItemDefinition Default(ItemSlot slot, string id, string hex = null) => new ItemDefinition(slot, id, 0, hex, isDefault: true);

        static ItemDefinition Item(ItemSlot slot, string id, long price, string hex = null) => new ItemDefinition(slot, id, price, hex, isDefault: false);

        static ItemDefinition[][] GroupBySlot()
        {
            var groups = new ItemDefinition[SlotCount][];
            for (int s = 0; s < SlotCount; s++)
                groups[s] = Array.FindAll(items, item => (int)item.Slot == s);
            return groups;
        }

        static Dictionary<string, ItemDefinition> IndexByKey()
        {
            var index = new Dictionary<string, ItemDefinition>();
            foreach (var item in items)
                index[item.Key] = item;
            return index;
        }
    }

    /// <summary>
    /// Como um carro está montado: cor e uma peça em cada vaga. Também serve para mostrar no
    /// menu uma combinação ainda não comprada.
    /// </summary>
    public sealed class CarLoadout
    {
        readonly ItemDefinition[] parts = new ItemDefinition[ItemCatalog.SlotCount];

        public PaintDefinition Paint { get; set; }

        /// <summary>Peça da vaga (a padrão se nenhuma foi escolhida). O cenário não fica no carro.</summary>
        public ItemDefinition this[ItemSlot slot]
        {
            get => parts[(int)slot] ?? ItemCatalog.DefaultFor(slot);
            set
            {
                if (slot == ItemSlot.Scenery)
                    return;
                parts[(int)slot] = value != null && value.Slot == slot ? value : null;
            }
        }

        /// <summary>O carro como sai da fábrica.</summary>
        public static CarLoadout Stock(CarDefinition car)
            => new CarLoadout { Paint = car != null ? CarCatalog.FindPaint(car.DefaultPaintId) : null };

        public CarLoadout Clone()
        {
            var copy = new CarLoadout { Paint = Paint };
            Array.Copy(parts, copy.parts, parts.Length);
            return copy;
        }

        /// <summary>Cópia com uma peça trocada (cenário é ignorado).</summary>
        public CarLoadout With(ItemDefinition item)
        {
            var copy = Clone();
            if (item != null)
                copy[item.Slot] = item;
            return copy;
        }

        public CarLoadout WithPaint(PaintDefinition paint)
        {
            var copy = Clone();
            copy.Paint = paint;
            return copy;
        }

        /// <summary>Mesmas peças em todas as vagas (a cor não conta).</summary>
        public bool SamePartsAs(CarLoadout other)
        {
            if (other == null)
                return false;
            foreach (var slot in ItemCatalog.CarSlots)
            {
                if (this[slot] != other[slot])
                    return false;
            }
            return true;
        }
    }
}
