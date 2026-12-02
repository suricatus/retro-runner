using System;

namespace RetroRunner.Driving
{
    /// <summary>
    /// Turbo: digitar acima de um ritmo por um tempo carrega a barra; cheia, ativa o turbo,
    /// que deixa o carro passar da velocidade máxima por alguns segundos.
    /// </summary>
    [Serializable]
    public sealed class BoostSettings
    {
        public bool enabled = true;

        /// <summary>Ritmo mínimo que carrega o turbo.</summary>
        public double thresholdKeysPerSecond = 4;

        /// <summary>Segundos digitando acima do mínimo para encher a barra.</summary>
        public double secondsToCharge = 10;

        /// <summary>Segundos para a barra esvaziar quando o ritmo cai.</summary>
        public double secondsToDrain = 20;

        /// <summary>Duração do turbo.</summary>
        public double durationSeconds = 6;

        /// <summary>Bônus na velocidade-alvo, como fração da máxima do carro (0,2 = +20%).</summary>
        public double topSpeedBonus = 0.2;

        public static BoostSettings Default => new BoostSettings();

        public static BoostSettings Disabled => new BoostSettings { enabled = false };
    }
}
