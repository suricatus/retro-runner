using NUnit.Framework;
using RetroRunner.Driving;
using RetroRunner.Progression;

namespace RetroRunner.Tests
{
    public class SpeedModelTests
    {
        const double Dt = 1.0 / 60.0;

        static CarStats Sporty => CarCatalog.Starter(CarArchetype.Sporty).Stats;
        static CarStats Heavy => CarCatalog.Starter(CarArchetype.Heavy).Stats;

        static void Run(SpeedModel model, double keysPerSecond, double seconds)
        {
            int frames = (int)(seconds / Dt);
            for (int i = 0; i < frames; i++)
                model.Tick(keysPerSecond, Dt);
        }

        [Test]
        public void StartsAndStaysAtCruiseWithoutTyping()
        {
            var car = Sporty;
            var model = new SpeedModel(car, BoostSettings.Disabled);
            Run(model, 0, 30);
            Assert.AreEqual(car.cruiseSpeedKmh, model.SpeedKmh, 1e-6);
        }

        [Test]
        public void FastTypingReachesTopSpeed()
        {
            foreach (var definition in CarCatalog.Cars)
            {
                var car = definition.Stats;
                var model = new SpeedModel(car, BoostSettings.Disabled);
                Run(model, 20, 30);
                Assert.AreEqual(car.topSpeedKmh, model.SpeedKmh, 1e-6, car.id);
            }
        }

        [Test]
        public void TargetSpeedGrowsWithTypingRate()
        {
            foreach (var definition in CarCatalog.Cars)
            {
                var car = definition.Stats;
                double previous = SpeedModel.ComputeTargetSpeed(car, 0);
                for (double kps = 0.5; kps <= 12; kps += 0.5)
                {
                    double target = SpeedModel.ComputeTargetSpeed(car, kps);
                    Assert.GreaterOrEqual(target, previous, car.id);
                    Assert.LessOrEqual(target, car.topSpeedKmh, car.id);
                    previous = target;
                }
            }
        }

        [Test]
        public void SlowsBackToCruiseWhenTypingStops()
        {
            var car = Sporty;
            var model = new SpeedModel(car, BoostSettings.Disabled);
            Run(model, 10, 10);
            Run(model, 0, 30);
            Assert.AreEqual(car.cruiseSpeedKmh, model.SpeedKmh, 1e-6);
        }

        [Test]
        public void HeavyCarKeepsSpeedLongerThanSportyCar()
        {
            var sporty = new SpeedModel(Sporty, BoostSettings.Disabled);
            var heavy = new SpeedModel(Heavy, BoostSettings.Disabled);
            Run(sporty, 20, 20);
            Run(heavy, 20, 20);
            Run(sporty, 0, 3);
            Run(heavy, 0, 3);
            double sportyLost = sporty.Car.topSpeedKmh - sporty.SpeedKmh;
            double heavyLost = heavy.Car.topSpeedKmh - heavy.SpeedKmh;
            Assert.Less(heavyLost, sportyLost);
        }

        [Test]
        public void DistanceAndPointsFollowSpeed()
        {
            var car = Sporty;
            car.cruiseSpeedKmh = 60;
            car.pointsPerKm = 10;
            var model = new SpeedModel(car, BoostSettings.Disabled);
            Run(model, 0, 60); // 60 km/h por 1 minuto = 1 km
            Assert.AreEqual(1.0, model.DistanceKm, 0.01);
            Assert.AreEqual(10.0, model.Points, 0.1);
        }

        [Test]
        public void TickReturnsWhatWasAdded()
        {
            var model = new SpeedModel(Sporty, BoostSettings.Disabled);
            double km = 0, points = 0;
            for (int i = 0; i < 600; i++)
            {
                var step = model.Tick(5, Dt);
                km += step.Km;
                points += step.Points;
            }
            Assert.AreEqual(model.DistanceKm, km, 1e-9);
            Assert.AreEqual(model.Points, points, 1e-9);
            Assert.AreEqual(0, model.Tick(5, 0).Km);
        }

        [Test]
        public void SustainedTypingTriggersBoostThatEnds()
        {
            var boost = BoostSettings.Default;
            var car = Sporty;
            var model = new SpeedModel(car, boost);

            Run(model, boost.thresholdKeysPerSecond + 2, boost.secondsToCharge + 0.5);
            Assert.IsTrue(model.IsBoosting);

            Run(model, boost.thresholdKeysPerSecond + 2, 2);
            Assert.Greater(model.SpeedKmh, car.topSpeedKmh * 0.9);

            Run(model, 0, boost.durationSeconds);
            Assert.IsFalse(model.IsBoosting);
        }

        [Test]
        public void BoostChargeDrainsWhenTypingSlows()
        {
            var boost = BoostSettings.Default;
            var model = new SpeedModel(Sporty, boost);
            Run(model, boost.thresholdKeysPerSecond + 1, boost.secondsToCharge * 0.5);
            double charged = model.BoostCharge01;
            Run(model, 0, 2);
            Assert.Less(model.BoostCharge01, charged);
            Assert.IsFalse(model.IsBoosting);
        }

        [Test]
        public void ChangingCarKeepsTotals()
        {
            var model = new SpeedModel(Sporty, BoostSettings.Disabled);
            Run(model, 5, 30);
            double distance = model.DistanceKm;
            double points = model.Points;
            model.SetCar(Heavy);
            Assert.AreEqual(distance, model.DistanceKm, 1e-9);
            Assert.AreEqual(points, model.Points, 1e-9);
        }
    }
}
