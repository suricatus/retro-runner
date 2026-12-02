using System.Collections.Generic;
using NUnit.Framework;
using RetroRunner.Progression;
using UnityEngine;

namespace RetroRunner.Tests
{
    public class CatalogTests
    {
        [Test]
        public void IdsAreUnique()
        {
            var cars = new HashSet<string>();
            foreach (var car in CarCatalog.Cars)
                Assert.IsTrue(cars.Add(car.Id), car.Id);

            var paints = new HashSet<string>();
            foreach (var paint in CarCatalog.Paints)
                Assert.IsTrue(paints.Add(paint.Id), paint.Id);
        }

        [Test]
        public void EveryArchetypeHasOneCarPerTier()
        {
            Assert.AreEqual(9, CarCatalog.Cars.Count);
            foreach (CarArchetype archetype in System.Enum.GetValues(typeof(CarArchetype)))
            {
                for (int tier = 1; tier <= CarCatalog.MaxTier; tier++)
                    Assert.IsNotNull(CarCatalog.Get(archetype, tier), $"{archetype} nível {tier}");
            }
        }

        [Test]
        public void StartersAreTheTierOneCarOfEachArchetype()
        {
            Assert.AreEqual(3, CarCatalog.Starters.Count);
            var archetypes = new HashSet<CarArchetype>();
            foreach (var car in CarCatalog.Starters)
            {
                Assert.IsTrue(car.IsStarter);
                Assert.AreEqual(1, car.Tier);
                Assert.IsTrue(archetypes.Add(car.Archetype));
            }
        }

        [Test]
        public void PricesGrowWithTier()
        {
            foreach (CarArchetype archetype in System.Enum.GetValues(typeof(CarArchetype)))
            {
                for (int tier = 1; tier < CarCatalog.MaxTier; tier++)
                    Assert.Greater(CarCatalog.Get(archetype, tier + 1).Price, CarCatalog.Get(archetype, tier).Price);
            }
        }

        [Test]
        public void DefaultPaintsExistAndColorsParse()
        {
            foreach (var car in CarCatalog.Cars)
                Assert.IsNotNull(CarCatalog.FindPaint(car.DefaultPaintId), car.Id);

            foreach (var paint in CarCatalog.Paints)
            {
                Assert.IsTrue(ColorUtility.TryParseHtmlString(paint.Hex, out _), paint.Id);
                Assert.Greater(paint.Price, 0, paint.Id);
            }
        }

        [Test]
        public void StatsAreIndependentCopiesWithTheCarId()
        {
            var car = CarCatalog.Cars[0];
            var stats = car.Stats;
            double original = stats.topSpeedKmh;
            stats.topSpeedKmh = 1;

            Assert.AreEqual(original, car.Stats.topSpeedKmh);
            Assert.AreEqual(car.Id, car.Stats.id);
        }

        [Test]
        public void VisualsHavePositiveSizes()
        {
            foreach (var car in CarCatalog.Cars)
            {
                var v = car.Visual;
                Assert.Greater(v.length, 0, car.Id);
                Assert.Greater(v.width, 0, car.Id);
                Assert.Greater(v.bodyHeight, 0, car.Id);
                Assert.Greater(v.cabinHeight, 0, car.Id);
                Assert.Greater(v.wheelRadius, 0, car.Id);
                Assert.Less(v.cabinLength, v.length, car.Id);
            }
        }

        [Test]
        public void FindReturnsNullForUnknownIds()
        {
            Assert.IsNull(CarCatalog.FindCar("nope"));
            Assert.IsNull(CarCatalog.FindCar(null));
            Assert.IsNull(CarCatalog.FindPaint(""));
        }
    }
}
