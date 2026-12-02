using System;
using NUnit.Framework;
using RetroRunner.Driving;
using RetroRunner.Typing;

namespace RetroRunner.Tests
{
    /// <summary>
    /// Regras de design dos carros iniciais, simulando 10 minutos de digitação com o medidor
    /// de ritmo e o modelo de velocidade juntos (inclui turbo).
    /// </summary>
    public class StarterBalanceTests
    {
        public enum TypingStyle
        {
            Bursts,     // 2 s digitando, 4 s parado (chat, e-mail)
            Continuous, // digitando sem parar (texto, código)
            Sporadic,   // 5 s digitando, 20 s parado
            Idle,       // sem digitar
        }

        static double KeysPerSecond(TypingStyle style, double t)
        {
            switch (style)
            {
                case TypingStyle.Bursts: return t % 6 < 2 ? 6 : 0;
                case TypingStyle.Continuous: return 6;
                case TypingStyle.Sporadic: return t % 25 < 5 ? 5 : 0;
                default: return 0;
            }
        }

        /// <summary>Velocidade média (km/h) de um carro num estilo de digitação.</summary>
        public static double AverageSpeedKmh(CarStats car, TypingStyle style, double minutes = 10)
        {
            var meter = new TypingRateMeter();
            var model = new SpeedModel(car);
            const double dt = 1.0 / 30.0;
            uint seed = 7;
            double carry = 0;
            int frames = (int)(minutes * 60 / dt);

            for (int i = 0; i < frames; i++)
            {
                // Gerador próprio (xorshift) para o resultado não depender da versão do .NET.
                seed ^= seed << 13;
                seed ^= seed >> 17;
                seed ^= seed << 5;
                double jitter = 0.5 + seed / (double)uint.MaxValue;

                carry += KeysPerSecond(style, i * dt) * dt * jitter;
                int keys = (int)carry;
                carry -= keys;

                meter.Tick(keys, dt);
                model.Tick(meter.KeysPerSecond, dt);
            }

            return model.DistanceKm / (minutes / 60.0);
        }

        static void AssertBest(CarStats expected, TypingStyle style)
        {
            double best = AverageSpeedKmh(expected, style);
            foreach (var other in CarPresets.Starters)
            {
                if (other.id == expected.id)
                    continue;
                double speed = AverageSpeedKmh(other, style);
                Assert.Greater(best, speed, $"{expected.displayName} deveria render mais que {other.displayName} em {style}");
            }
        }

        [Test]
        public void SportyWinsInBursts() => AssertBest(CarPresets.Sporty, TypingStyle.Bursts);

        [Test]
        public void PowerfulWinsInContinuousTyping() => AssertBest(CarPresets.Powerful, TypingStyle.Continuous);

        [Test]
        public void HeavyWinsInSporadicTyping() => AssertBest(CarPresets.Heavy, TypingStyle.Sporadic);

        [Test]
        public void StartersAreBalancedOverall()
        {
            // Média dos estilos com digitação: nenhum carro inicial deve passar 10% do mais fraco.
            double min = double.MaxValue, max = 0;
            foreach (var car in CarPresets.Starters)
            {
                double average = (AverageSpeedKmh(car, TypingStyle.Bursts)
                    + AverageSpeedKmh(car, TypingStyle.Continuous)
                    + AverageSpeedKmh(car, TypingStyle.Sporadic)) / 3;
                min = Math.Min(min, average);
                max = Math.Max(max, average);
            }

            Assert.LessOrEqual(max / min, 1.10, $"min {min:0} km/h, max {max:0} km/h");
        }
    }
}
