using System;

namespace RetroRunner.Driving
{
    /// <summary>
    /// Atributos de direção de um carro. Cada carro premia um jeito de digitar
    /// (veja <see cref="CarPresets"/>).
    /// </summary>
    [Serializable]
    public sealed class CarStats
    {
        public string id;
        public string displayName;

        /// <summary>Velocidade sem digitar. O carro nunca fica abaixo dela.</summary>
        public double cruiseSpeedKmh;

        /// <summary>Velocidade máxima digitando (sem turbo).</summary>
        public double topSpeedKmh;

        /// <summary>Quão rápido sobe até a velocidade-alvo.</summary>
        public double accelerationKmhPerSecond;

        /// <summary>Quão rápido volta ao cruzeiro quando a digitação diminui.</summary>
        public double decelerationKmhPerSecond;

        /// <summary>Ritmo de digitação que leva à velocidade máxima.</summary>
        public double keysPerSecondForTopSpeed;

        /// <summary>
        /// Curva de resposta: abaixo de 1, os primeiros toques rendem mais (retorno decrescente).
        /// </summary>
        public double responseExponent;

        /// <summary>Pontos ganhos a cada km percorrido.</summary>
        public double pointsPerKm;

        public CarStats Clone() => (CarStats)MemberwiseClone();
    }
}
