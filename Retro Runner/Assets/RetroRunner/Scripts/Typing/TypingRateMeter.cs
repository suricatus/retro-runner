using System;

namespace RetroRunner.Typing
{
    /// <summary>
    /// Converte teclas em "teclas por segundo" suavizadas, com média móvel exponencial:
    /// cada tecla soma 1/τ ao ritmo, e o ritmo decai com e^(-dt/τ).
    /// Digitando k teclas/s de forma constante, o ritmo converge para k, em qualquer taxa de quadros.
    /// Sem dependência do Unity, para poder ser testado isoladamente.
    /// </summary>
    public sealed class TypingRateMeter
    {
        /// <summary>Quanto tempo o ritmo "lembra" da digitação. Maior = mais suave e mais lento.</summary>
        public const double DefaultTimeConstantSeconds = 1.5;

        /// <summary>Teto de ritmo considerado. Quem digita muito rápido fica por volta de 10 teclas/s.</summary>
        public const double DefaultMaxKeysPerSecond = 15.0;

        readonly double timeConstantSeconds;
        readonly double maxKeysPerSecond;

        public TypingRateMeter(
            double timeConstantSeconds = DefaultTimeConstantSeconds,
            double maxKeysPerSecond = DefaultMaxKeysPerSecond)
        {
            if (timeConstantSeconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(timeConstantSeconds));
            if (maxKeysPerSecond <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxKeysPerSecond));

            this.timeConstantSeconds = timeConstantSeconds;
            this.maxKeysPerSecond = maxKeysPerSecond;
        }

        public double KeysPerSecond { get; private set; }

        /// <summary>Total de teclas recebidas desde o início (para estatísticas).</summary>
        public long TotalKeystrokes { get; private set; }

        public void Tick(int keystrokes, double deltaSeconds)
        {
            if (keystrokes < 0)
                keystrokes = 0;
            if (deltaSeconds < 0)
                deltaSeconds = 0;

            TotalKeystrokes += keystrokes;

            double rate = KeysPerSecond * Math.Exp(-deltaSeconds / timeConstantSeconds);
            rate += keystrokes / timeConstantSeconds;
            KeysPerSecond = Math.Min(rate, maxKeysPerSecond);
        }

        public void Reset()
        {
            KeysPerSecond = 0;
        }
    }
}
