using System;
using System.Collections.Generic;
using RetroRunner.Driving;

namespace RetroRunner.Progression
{
    /// <summary>Jeito de digitar que cada tipo de carro premia.</summary>
    public enum CarArchetype
    {
        /// <summary>Acelera rápido. Rende mais em rajadas curtas (chat, e-mail).</summary>
        Sporty,

        /// <summary>Máxima alta, mas demora a chegar. Rende mais digitando sem parar.</summary>
        Powerful,

        /// <summary>Cruzeiro alto e perde velocidade devagar. Rende mais digitando de vez em quando.</summary>
        Heavy,
    }

    /// <summary>
    /// Proporções do carro provisório, em metros. Também desenham a silhueta nos cartões do menu.
    /// </summary>
    [Serializable]
    public sealed class CarVisual
    {
        public float length;
        public float width;
        public float groundClearance;
        public float bodyHeight;
        public float cabinHeight;
        public float cabinLength;

        /// <summary>Posição da cabine ao longo do carro (negativo = mais para trás).</summary>
        public float cabinOffsetZ;

        public float wheelRadius;
        public bool spoiler;
    }

    public sealed class CarDefinition
    {
        readonly CarStats stats;

        public CarDefinition(string id, CarArchetype archetype, int tier, long price, string defaultPaintId, CarStats stats, CarVisual visual)
        {
            Id = id;
            Archetype = archetype;
            Tier = tier;
            Price = price;
            DefaultPaintId = defaultPaintId;
            this.stats = stats;
            this.stats.id = id;
            Visual = visual;
        }

        public string Id { get; }
        public CarArchetype Archetype { get; }

        /// <summary>1 = inicial (escolhido no tutorial), 2 e 3 = versões melhores do mesmo tipo.</summary>
        public int Tier { get; }

        public long Price { get; }

        /// <summary>Cor de fábrica: sempre liberada neste carro, sem comprar.</summary>
        public string DefaultPaintId { get; }

        public CarVisual Visual { get; }

        public bool IsStarter => Tier == 1;

        /// <summary>Cópia dos atributos de direção (pode ser alterada sem afetar o catálogo).</summary>
        public CarStats Stats => stats.Clone();

        public string NameKey => "car." + Id;
        public string ArchetypeKey => ArchetypeKeyOf(Archetype);
        public string ArchetypeDescriptionKey => ArchetypeKey + ".desc";

        public static string ArchetypeKeyOf(CarArchetype archetype)
        {
            switch (archetype)
            {
                case CarArchetype.Sporty: return "archetype.sporty";
                case CarArchetype.Powerful: return "archetype.powerful";
                default: return "archetype.heavy";
            }
        }
    }

    public sealed class PaintDefinition
    {
        public PaintDefinition(string id, string hex, long price)
        {
            Id = id;
            Hex = hex;
            Price = price;
        }

        public string Id { get; }

        /// <summary>Cor em sRGB, no formato #RRGGBB.</summary>
        public string Hex { get; }

        public long Price { get; }

        public string NameKey => "paint." + Id;
    }

    /// <summary>
    /// Todos os carros e cores do jogo. Três tipos de carro com três níveis cada; os do nível 1
    /// são os iniciais do tutorial. Em cada nível, cada tipo rende mais no seu estilo de
    /// digitação e os três ficam equilibrados na média (garantido em BalanceTests).
    ///
    /// Médias simuladas em km/h (rajadas / contínuo / esporádico / parado):
    ///   Faísca 140/216/89/50    Trovão 110/258/69/40    Búfalo 130/186/110/80
    ///   Corisco 163/243/103/55  Rugido 139/292/81/44    Mamute 148/210/131/88
    ///   Meteoro 186/271/118/60  Vulcão 167/327/94/48    Colosso 165/234/152/96
    ///
    /// Digitando de forma variada, um carro inicial rende uns 1.450 pontos por hora.
    /// </summary>
    public static class CarCatalog
    {
        static readonly CarDefinition[] cars =
        {
            Car("spark", CarArchetype.Sporty, 1, 5_000, "red", 50, 200, 55, 20, 6, 0.55, 10),
            Car("thunder", CarArchetype.Powerful, 1, 5_000, "orange", 40, 285, 20, 16, 8, 0.8, 10),
            Car("buffalo", CarArchetype.Heavy, 1, 5_000, "teal", 80, 180, 14, 4, 7.5, 0.85, 10),

            Car("bolt", CarArchetype.Sporty, 2, 20_000, "yellow", 55, 225, 62, 19, 6, 0.55, 12),
            Car("roar", CarArchetype.Powerful, 2, 20_000, "black", 44, 320, 23, 15, 8, 0.8, 12),
            Car("mammoth", CarArchetype.Heavy, 2, 20_000, "lime", 88, 200, 16, 3.6, 7.5, 0.85, 12),

            Car("meteor", CarArchetype.Sporty, 3, 60_000, "purple", 60, 250, 70, 18, 6, 0.55, 15),
            Car("volcano", CarArchetype.Powerful, 3, 60_000, "red", 48, 355, 26, 14, 8, 0.8, 15),
            Car("colossus", CarArchetype.Heavy, 3, 60_000, "graphite", 96, 220, 18, 3.2, 7.5, 0.85, 15),
        };

        static readonly PaintDefinition[] paints =
        {
            new PaintDefinition("white", "#EDEDF2", 500),
            new PaintDefinition("graphite", "#3A3A42", 500),
            new PaintDefinition("red", "#E01F33", 1_000),
            new PaintDefinition("orange", "#FF9E1A", 1_000),
            new PaintDefinition("yellow", "#FFD21F", 1_000),
            new PaintDefinition("teal", "#1A9EB8", 1_000),
            new PaintDefinition("lime", "#8BE01F", 1_500),
            new PaintDefinition("blue", "#2457E0", 1_500),
            new PaintDefinition("purple", "#7A2FD6", 1_500),
            new PaintDefinition("black", "#121216", 2_000),
            new PaintDefinition("pink", "#FF3DA8", 2_500),
            new PaintDefinition("gold", "#D4AF37", 10_000),
        };

        static readonly CarDefinition[] starters = Array.FindAll(cars, c => c.IsStarter);

        /// <summary>Em ordem de nível e, dentro do nível, de tipo (grade de 3 colunas).</summary>
        public static IReadOnlyList<CarDefinition> Cars => cars;

        public static IReadOnlyList<PaintDefinition> Paints => paints;

        /// <summary>Os três carros do tutorial: esportivo, potente e grande porte.</summary>
        public static IReadOnlyList<CarDefinition> Starters => starters;

        public static int MaxTier => 3;

        // Referências para as barras de atributos (o maior valor do catálogo enche a barra).
        public static double MaxAcceleration { get; } = Max(c => c.Stats.accelerationKmhPerSecond);
        public static double MaxTopSpeed { get; } = Max(c => c.Stats.topSpeedKmh);
        public static double MaxCruise { get; } = Max(c => c.Stats.cruiseSpeedKmh);
        public static double MinDeceleration { get; } = -Max(c => -c.Stats.decelerationKmhPerSecond);

        public static CarDefinition FindCar(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            foreach (var car in cars)
            {
                if (car.Id == id)
                    return car;
            }
            return null;
        }

        public static PaintDefinition FindPaint(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            foreach (var paint in paints)
            {
                if (paint.Id == id)
                    return paint;
            }
            return null;
        }

        public static CarDefinition Get(CarArchetype archetype, int tier)
        {
            foreach (var car in cars)
            {
                if (car.Archetype == archetype && car.Tier == tier)
                    return car;
            }
            return null;
        }

        public static CarDefinition Starter(CarArchetype archetype) => Get(archetype, 1);

        static CarDefinition Car(string id, CarArchetype archetype, int tier, long price, string defaultPaint,
            double cruise, double top, double acceleration, double deceleration, double keysForTop, double exponent, double pointsPerKm)
        {
            var stats = new CarStats
            {
                cruiseSpeedKmh = cruise,
                topSpeedKmh = top,
                accelerationKmhPerSecond = acceleration,
                decelerationKmhPerSecond = deceleration,
                keysPerSecondForTopSpeed = keysForTop,
                responseExponent = exponent,
                pointsPerKm = pointsPerKm,
            };
            return new CarDefinition(id, archetype, tier, price, defaultPaint, stats, VisualFor(archetype, tier));
        }

        static CarVisual VisualFor(CarArchetype archetype, int tier)
        {
            float grow = (tier - 1) * 0.1f;
            switch (archetype)
            {
                case CarArchetype.Sporty:
                    return new CarVisual
                    {
                        length = 4.3f + grow, width = 1.9f, groundClearance = 0.28f, bodyHeight = 0.48f,
                        cabinHeight = 0.4f - grow * 0.2f, cabinLength = 1.9f, cabinOffsetZ = -0.35f,
                        wheelRadius = 0.35f, spoiler = tier >= 2,
                    };
                case CarArchetype.Powerful:
                    return new CarVisual
                    {
                        length = 4.6f + grow, width = 2.0f + grow * 0.5f, groundClearance = 0.3f, bodyHeight = 0.6f,
                        cabinHeight = 0.44f, cabinLength = 1.9f, cabinOffsetZ = -0.65f,
                        wheelRadius = 0.38f + grow * 0.2f, spoiler = tier >= 3,
                    };
                default:
                    return new CarVisual
                    {
                        length = 4.8f + grow, width = 2.1f, groundClearance = 0.45f + grow * 0.3f, bodyHeight = 0.85f,
                        cabinHeight = 0.7f, cabinLength = 2.9f, cabinOffsetZ = -0.55f,
                        wheelRadius = 0.44f + grow * 0.3f, spoiler = false,
                    };
            }
        }

        static double Max(Func<CarDefinition, double> value)
        {
            double max = double.MinValue;
            foreach (var car in cars)
                max = Math.Max(max, value(car));
            return max;
        }
    }
}
