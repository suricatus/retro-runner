namespace RetroRunner.Driving
{
    /// <summary>
    /// Os três carros iniciais do tutorial. Cada um rende mais num estilo de digitação, e na
    /// média dos estilos os três ficam equilibrados (garantido por StarterBalanceTests).
    /// Médias simuladas em km/h (rajadas / contínuo / esporádico / parado):
    ///   Esportivo     139 / 215 /  89 / 50
    ///   Potente       110 / 258 /  69 / 40
    ///   Grande porte  130 / 185 / 110 / 80
    /// Valores provisórios, para ajustar jogando.
    /// </summary>
    public static class CarPresets
    {
        /// <summary>Acelera muito rápido. Rende mais em rajadas curtas (chat, e-mail).</summary>
        public static CarStats Sporty => new CarStats
        {
            id = "starter_sporty",
            displayName = "Esportivo",
            cruiseSpeedKmh = 50,
            topSpeedKmh = 200,
            accelerationKmhPerSecond = 55,
            decelerationKmhPerSecond = 20,
            keysPerSecondForTopSpeed = 6,
            responseExponent = 0.55,
            pointsPerKm = 10,
        };

        /// <summary>Máxima alta, mas demora a chegar. Rende mais digitando sem parar (texto, código).</summary>
        public static CarStats Powerful => new CarStats
        {
            id = "starter_powerful",
            displayName = "Potente",
            cruiseSpeedKmh = 40,
            topSpeedKmh = 285,
            accelerationKmhPerSecond = 20,
            decelerationKmhPerSecond = 16,
            keysPerSecondForTopSpeed = 8,
            responseExponent = 0.8,
            pointsPerKm = 10,
        };

        /// <summary>Cruzeiro alto e desacelera devagar. Rende mais digitando de vez em quando.</summary>
        public static CarStats Heavy => new CarStats
        {
            id = "starter_heavy",
            displayName = "Grande porte",
            cruiseSpeedKmh = 80,
            topSpeedKmh = 180,
            accelerationKmhPerSecond = 14,
            decelerationKmhPerSecond = 4,
            keysPerSecondForTopSpeed = 7.5,
            responseExponent = 0.85,
            pointsPerKm = 10,
        };

        public static CarStats[] Starters => new[] { Sporty, Powerful, Heavy };
    }
}
