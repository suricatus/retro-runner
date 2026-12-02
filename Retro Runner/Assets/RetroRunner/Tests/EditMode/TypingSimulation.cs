using System.Collections.Generic;
using RetroRunner.Driving;
using RetroRunner.Typing;

namespace RetroRunner.Tests
{
    public enum TypingStyle
    {
        Bursts,     // 2 s digitando, 4 s parado (chat, e-mail)
        Continuous, // digitando sem parar (texto, código)
        Sporadic,   // 5 s digitando, 20 s parado
        Idle,       // sem digitar
    }

    /// <summary>
    /// Simula minutos de digitação com o medidor de ritmo e o modelo de velocidade juntos
    /// (inclui turbo). Resultados guardados em cache: são determinísticos.
    /// </summary>
    public static class TypingSimulation
    {
        public static readonly TypingStyle[] TypingStyles = { TypingStyle.Bursts, TypingStyle.Continuous, TypingStyle.Sporadic };

        static readonly Dictionary<(string, TypingStyle), double> cache = new Dictionary<(string, TypingStyle), double>();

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

        /// <summary>Velocidade média (km/h) de um carro em 10 minutos num estilo de digitação.</summary>
        public static double AverageSpeedKmh(CarStats car, TypingStyle style)
        {
            var key = (car.id, style);
            if (car.id != null && cache.TryGetValue(key, out double cached))
                return cached;

            const double minutes = 10;
            const double dt = 1.0 / 30.0;
            var meter = new TypingRateMeter();
            var model = new SpeedModel(car);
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

            double average = model.DistanceKm / (minutes / 60.0);
            if (car.id != null)
                cache[key] = average;
            return average;
        }

        /// <summary>Média dos três estilos com digitação.</summary>
        public static double MixedAverageSpeedKmh(CarStats car)
        {
            double sum = 0;
            foreach (var style in TypingStyles)
                sum += AverageSpeedKmh(car, style);
            return sum / TypingStyles.Length;
        }
    }
}
