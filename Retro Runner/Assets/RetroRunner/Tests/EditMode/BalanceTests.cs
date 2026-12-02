using System;
using NUnit.Framework;
using RetroRunner.Progression;

namespace RetroRunner.Tests
{
    /// <summary>
    /// Regras de design do catálogo: em cada nível, cada tipo de carro ganha no seu estilo de
    /// digitação e os três ficam equilibrados; subir de nível sempre compensa.
    /// </summary>
    public class BalanceTests
    {
        static readonly CarArchetype[] Archetypes = { CarArchetype.Sporty, CarArchetype.Powerful, CarArchetype.Heavy };

        static void AssertBest(CarArchetype archetype, int tier, TypingStyle style)
        {
            var expected = CarCatalog.Get(archetype, tier);
            double best = TypingSimulation.AverageSpeedKmh(expected.Stats, style);
            foreach (var other in Archetypes)
            {
                if (other == archetype)
                    continue;
                var rival = CarCatalog.Get(other, tier);
                double speed = TypingSimulation.AverageSpeedKmh(rival.Stats, style);
                Assert.Greater(best, speed, $"{expected.Id} deveria render mais que {rival.Id} em {style}");
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void SportyWinsInBursts(int tier) => AssertBest(CarArchetype.Sporty, tier, TypingStyle.Bursts);

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void PowerfulWinsInContinuousTyping(int tier) => AssertBest(CarArchetype.Powerful, tier, TypingStyle.Continuous);

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void HeavyWinsInSporadicTyping(int tier) => AssertBest(CarArchetype.Heavy, tier, TypingStyle.Sporadic);

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void TierIsBalancedOverall(int tier)
        {
            // Média dos estilos com digitação: nenhum carro do nível passa 10% do mais fraco.
            double min = double.MaxValue, max = 0;
            foreach (var archetype in Archetypes)
            {
                double average = TypingSimulation.MixedAverageSpeedKmh(CarCatalog.Get(archetype, tier).Stats);
                min = Math.Min(min, average);
                max = Math.Max(max, average);
            }

            Assert.LessOrEqual(max / min, 1.10, $"nível {tier}: min {min:0} km/h, max {max:0} km/h");
        }

        [Test]
        public void HigherTiersAreFasterInEveryStyle()
        {
            foreach (var archetype in Archetypes)
            {
                for (int tier = 1; tier < CarCatalog.MaxTier; tier++)
                {
                    var lower = CarCatalog.Get(archetype, tier);
                    var higher = CarCatalog.Get(archetype, tier + 1);
                    foreach (TypingStyle style in Enum.GetValues(typeof(TypingStyle)))
                    {
                        Assert.Greater(TypingSimulation.AverageSpeedKmh(higher.Stats, style),
                            TypingSimulation.AverageSpeedKmh(lower.Stats, style), $"{higher.Id} x {lower.Id} em {style}");
                    }
                }
            }
        }

        [Test]
        public void HigherTiersEarnMorePointsPerHour()
        {
            foreach (var archetype in Archetypes)
            {
                double previous = 0;
                for (int tier = 1; tier <= CarCatalog.MaxTier; tier++)
                {
                    var stats = CarCatalog.Get(archetype, tier).Stats;
                    double pointsPerHour = TypingSimulation.MixedAverageSpeedKmh(stats) * stats.pointsPerKm;
                    Assert.Greater(pointsPerHour, previous * 1.2, $"{archetype} nível {tier}");
                    previous = pointsPerHour;
                }
            }
        }
    }
}
