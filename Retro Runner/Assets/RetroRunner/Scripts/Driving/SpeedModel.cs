using System;

namespace RetroRunner.Driving
{
    /// <summary>
    /// Regras de velocidade, distância e pontos. Sem dependência do Unity, para poder ser
    /// testado isoladamente.
    ///
    /// Velocidade-alvo = cruzeiro + (máxima - cruzeiro) × (ritmo / ritmoMáximo)^expoente,
    /// mais o bônus do turbo. O carro acelera ou desacelera em direção ao alvo com as taxas
    /// do carro e nunca fica abaixo do cruzeiro. Pontos = km percorridos × pontos por km.
    /// </summary>
    public sealed class SpeedModel
    {
        readonly BoostSettings boost;
        double boostTimeLeft;

        public SpeedModel(CarStats car, BoostSettings boost = null)
        {
            Car = car ?? throw new ArgumentNullException(nameof(car));
            this.boost = boost ?? BoostSettings.Default;
            SpeedKmh = car.cruiseSpeedKmh;
            TargetSpeedKmh = car.cruiseSpeedKmh;
        }

        public CarStats Car { get; private set; }
        public double SpeedKmh { get; private set; }
        public double TargetSpeedKmh { get; private set; }
        /// <summary>Distância desta sessão.</summary>
        public double DistanceKm { get; private set; }

        /// <summary>Pontos desta sessão.</summary>
        public double Points { get; private set; }

        /// <summary>Carga do turbo, de 0 a 1. Fica em 0 enquanto o turbo está ativo.</summary>
        public double BoostCharge01 { get; private set; }

        public bool IsBoosting => boostTimeLeft > 0;

        /// <summary>Fração restante do turbo ativo, de 0 a 1.</summary>
        public double BoostTimeLeft01 => boost.durationSeconds > 0 ? boostTimeLeft / boost.durationSeconds : 0;

        /// <summary>Maior velocidade que o carro atual alcança (com turbo).</summary>
        public double MaxReachableSpeedKmh => Car.topSpeedKmh * (1 + (boost.enabled ? boost.topSpeedBonus : 0));

        /// <summary>Troca de carro mantendo velocidade, distância e pontos.</summary>
        public void SetCar(CarStats car)
        {
            Car = car ?? throw new ArgumentNullException(nameof(car));
        }

        /// <summary>
        /// Avança a simulação. Devolve o que foi percorrido e ganho neste passo, para quem
        /// guarda o progresso somar à carteira.
        /// </summary>
        public TickResult Tick(double keysPerSecond, double deltaSeconds)
        {
            if (deltaSeconds <= 0)
                return default;

            UpdateBoost(keysPerSecond, deltaSeconds);

            TargetSpeedKmh = ComputeTargetSpeed(Car, keysPerSecond)
                + (IsBoosting ? Car.topSpeedKmh * boost.topSpeedBonus : 0);

            double rate = TargetSpeedKmh > SpeedKmh ? Car.accelerationKmhPerSecond : Car.decelerationKmhPerSecond;
            SpeedKmh = MoveTowards(SpeedKmh, TargetSpeedKmh, rate * deltaSeconds);
            SpeedKmh = Math.Max(SpeedKmh, Car.cruiseSpeedKmh);

            double km = SpeedKmh * deltaSeconds / 3600.0;
            double points = km * Car.pointsPerKm;
            DistanceKm += km;
            Points += points;
            return new TickResult(km, points);
        }

        /// <summary>Velocidade-alvo sem turbo para um ritmo de digitação.</summary>
        public static double ComputeTargetSpeed(CarStats car, double keysPerSecond)
        {
            double normalized = car.keysPerSecondForTopSpeed > 0
                ? Clamp01(keysPerSecond / car.keysPerSecondForTopSpeed)
                : 0;
            double curved = Math.Pow(normalized, car.responseExponent);
            return car.cruiseSpeedKmh + (car.topSpeedKmh - car.cruiseSpeedKmh) * curved;
        }

        void UpdateBoost(double keysPerSecond, double deltaSeconds)
        {
            if (!boost.enabled)
                return;

            if (IsBoosting)
            {
                boostTimeLeft = Math.Max(0, boostTimeLeft - deltaSeconds);
                return;
            }

            if (keysPerSecond >= boost.thresholdKeysPerSecond)
                BoostCharge01 += deltaSeconds / Math.Max(boost.secondsToCharge, 1e-6);
            else
                BoostCharge01 -= deltaSeconds / Math.Max(boost.secondsToDrain, 1e-6);

            BoostCharge01 = Clamp01(BoostCharge01);

            if (BoostCharge01 >= 1)
            {
                BoostCharge01 = 0;
                boostTimeLeft = boost.durationSeconds;
            }
        }

        static double MoveTowards(double current, double target, double maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta)
                return target;
            return current + Math.Sign(target - current) * maxDelta;
        }

        static double Clamp01(double value) => value < 0 ? 0 : value > 1 ? 1 : value;
    }

    /// <summary>Distância e pontos de um passo da simulação.</summary>
    public readonly struct TickResult
    {
        public TickResult(double km, double points)
        {
            Km = km;
            Points = points;
        }

        public double Km { get; }
        public double Points { get; }
    }
}
