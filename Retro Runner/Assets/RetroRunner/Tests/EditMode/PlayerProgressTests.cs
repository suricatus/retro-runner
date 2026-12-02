using System.Collections.Generic;
using NUnit.Framework;
using RetroRunner.Progression;

namespace RetroRunner.Tests
{
    public class PlayerProgressTests
    {
        /// <summary>Progresso logo depois do tutorial, já salvo.</summary>
        static PlayerProgress Started(string carId = "spark")
        {
            var progress = new PlayerProgress();
            Assert.IsTrue(progress.ChooseFirstCar(carId));
            progress.MarkSaved();
            return progress;
        }

        [Test]
        public void NewProgressStartsAtTheTutorial()
        {
            var progress = new PlayerProgress();
            Assert.IsFalse(progress.TutorialDone);
            Assert.IsNull(progress.SelectedCar);
            Assert.AreEqual(0, progress.Wallet);
            Assert.IsFalse(progress.IsDirty);
        }

        [Test]
        public void EarningsAreIgnoredBeforeTheTutorial()
        {
            var progress = new PlayerProgress();
            progress.AddEarnings(1, 10, 5, 100, 1);
            Assert.AreEqual(0, progress.Wallet);
            Assert.AreEqual(0, progress.LifetimeKm);
            Assert.IsFalse(progress.IsDirty);
        }

        [Test]
        public void ChoosingTheFirstCarGivesThatStarter()
        {
            var progress = new PlayerProgress();
            int changes = 0;
            progress.Changed += () => changes++;

            Assert.IsTrue(progress.ChooseFirstCar("thunder"));
            Assert.IsTrue(progress.TutorialDone);
            Assert.IsTrue(progress.OwnsCar("thunder"));
            Assert.AreEqual("thunder", progress.SelectedCar.Id);
            Assert.AreEqual(1, changes);
            Assert.IsTrue(progress.IsDirty);
        }

        [Test]
        public void FirstCarMustBeAStarterAndIsChosenOnlyOnce()
        {
            var progress = new PlayerProgress();
            Assert.IsFalse(progress.ChooseFirstCar("meteor"));
            Assert.IsFalse(progress.ChooseFirstCar("nope"));
            Assert.IsTrue(progress.ChooseFirstCar("spark"));
            Assert.IsFalse(progress.ChooseFirstCar("buffalo"));
            Assert.IsFalse(progress.OwnsCar("buffalo"));
            Assert.AreEqual("spark", progress.SelectedCar.Id);
        }

        [Test]
        public void EarningsGoToTheWalletAndTotalsWithoutRaisingChanged()
        {
            var progress = Started();
            int changes = 0;
            progress.Changed += () => changes++;

            progress.AddEarnings(2, 20, 30, 150, 60);
            progress.AddEarnings(1, 10.5, 10, 120, 30);

            Assert.AreEqual(30.5, progress.Wallet, 1e-9);
            Assert.AreEqual(30, progress.WalletPoints);
            Assert.AreEqual(30.5, progress.LifetimePoints, 1e-9);
            Assert.AreEqual(3, progress.LifetimeKm, 1e-9);
            Assert.AreEqual(40, progress.LifetimeKeystrokes);
            Assert.AreEqual(150, progress.BestSpeedKmh, 1e-9);
            Assert.AreEqual(90, progress.Data.playSeconds, 1e-9);
            Assert.AreEqual(0, changes);
            Assert.IsTrue(progress.IsDirty);
        }

        [Test]
        public void InvalidEarningsAreIgnored()
        {
            var progress = Started();
            progress.AddEarnings(double.NaN, double.PositiveInfinity, -5, double.NaN, -1);
            Assert.AreEqual(0, progress.Wallet);
            Assert.AreEqual(0, progress.LifetimeKm);
            Assert.AreEqual(0, progress.LifetimeKeystrokes);
        }

        [Test]
        public void BuyingACarNeedsEnoughPoints()
        {
            var progress = Started();
            progress.AddPoints(100);

            Assert.AreEqual(PurchaseResult.NotEnoughPoints, progress.BuyCar("bolt"));
            Assert.AreEqual(100, progress.Wallet);
            Assert.IsFalse(progress.OwnsCar("bolt"));
            Assert.AreEqual(CarCatalog.FindCar("bolt").Price - 100, progress.Missing(CarCatalog.FindCar("bolt").Price));
        }

        [Test]
        public void BuyingACarSpendsPointsAndSelectsIt()
        {
            var progress = Started();
            long price = CarCatalog.FindCar("bolt").Price;
            progress.AddPoints(price + 5);
            int changes = 0;
            progress.Changed += () => changes++;

            Assert.AreEqual(PurchaseResult.Purchased, progress.BuyCar("bolt"));
            Assert.AreEqual(5, progress.Wallet, 1e-9);
            Assert.AreEqual("bolt", progress.SelectedCar.Id);
            Assert.AreEqual(1, changes);

            Assert.AreEqual(PurchaseResult.AlreadyOwned, progress.BuyCar("bolt"));
            Assert.AreEqual(PurchaseResult.AlreadyOwned, progress.BuyCar("spark"));
            Assert.AreEqual(PurchaseResult.NotAllowed, progress.BuyCar("nope"));
        }

        [Test]
        public void CarsCannotBeBoughtBeforeTheTutorial()
        {
            var progress = new PlayerProgress();
            progress.AddPoints(1_000_000);
            Assert.AreEqual(PurchaseResult.NotAllowed, progress.BuyCar("bolt"));
        }

        [Test]
        public void OnlyOwnedCarsCanBeSelected()
        {
            var progress = Started();
            Assert.IsFalse(progress.SelectCar("bolt"));
            Assert.AreEqual("spark", progress.SelectedCar.Id);

            progress.AddPoints(CarCatalog.FindCar("bolt").Price);
            progress.BuyCar("bolt");
            Assert.IsTrue(progress.SelectCar("spark"));
            Assert.AreEqual("spark", progress.SelectedCar.Id);
        }

        [Test]
        public void FactoryPaintIsFreeAndOthersMustBeBought()
        {
            var progress = Started("spark");
            var spark = CarCatalog.FindCar("spark");

            Assert.AreEqual(spark.DefaultPaintId, progress.SelectedPaint.Id);
            Assert.IsTrue(progress.CanUsePaint(spark, CarCatalog.FindPaint(spark.DefaultPaintId)));
            Assert.IsFalse(progress.CanUsePaint(spark, CarCatalog.FindPaint("blue")));
            Assert.IsFalse(progress.ApplyPaint("blue"));
            Assert.AreEqual(PurchaseResult.NotEnoughPoints, progress.BuyPaint("blue"));
        }

        [Test]
        public void BoughtPaintGoesOnTheCurrentCarAndWorksOnOthers()
        {
            var progress = Started("spark");
            progress.AddPoints(CarCatalog.FindPaint("blue").Price + CarCatalog.FindCar("thunder").Price);

            Assert.AreEqual(PurchaseResult.Purchased, progress.BuyPaint("blue"));
            Assert.AreEqual("blue", progress.SelectedPaint.Id);
            Assert.AreEqual(PurchaseResult.AlreadyOwned, progress.BuyPaint("blue"));

            Assert.AreEqual(PurchaseResult.Purchased, progress.BuyCar("thunder"));
            Assert.AreEqual(CarCatalog.FindCar("thunder").DefaultPaintId, progress.SelectedPaint.Id);
            Assert.IsTrue(progress.ApplyPaint("blue"));
            Assert.AreEqual("blue", progress.SelectedPaint.Id);
        }

        [Test]
        public void PaintChoiceIsRememberedPerCar()
        {
            var progress = Started("spark");
            progress.AddPoints(100_000);
            Assert.AreEqual(PurchaseResult.Purchased, progress.BuyPaint("white")); // vai no Faísca
            Assert.AreEqual(PurchaseResult.Purchased, progress.BuyCar("bolt"));    // Corisco, cor de fábrica

            progress.SelectCar("spark");
            Assert.AreEqual("white", progress.SelectedPaint.Id);
            progress.SelectCar("bolt");
            Assert.AreEqual(CarCatalog.FindCar("bolt").DefaultPaintId, progress.SelectedPaint.Id);
        }

        [Test]
        public void LanguageChangeRaisesChangedAndIsSaved()
        {
            var progress = Started();
            int changes = 0;
            progress.Changed += () => changes++;

            progress.SetLanguage("en");
            progress.SetLanguage("en");

            Assert.AreEqual("en", progress.Language);
            Assert.AreEqual(1, changes);
            Assert.IsTrue(progress.IsDirty);
            progress.MarkSaved();
            Assert.IsFalse(progress.IsDirty);
        }

        [Test]
        public void SanitizeRepairsABrokenSave()
        {
            var data = new SaveData
            {
                wallet = -50,
                lifetimeKm = double.NaN,
                bestSpeedKmh = double.PositiveInfinity,
                tutorialDone = false,
                selectedCarId = "bolt",
                ownedCars = new List<string> { "spark", "nope", "spark", null },
                ownedPaints = null,
                paintChoices = new List<PaintChoice>
                {
                    new PaintChoice { carId = "spark", paintId = "gold" }, // não comprada
                    new PaintChoice { carId = "ghost", paintId = "red" },
                    null,
                },
                language = null,
            };

            var progress = new PlayerProgress(data);

            Assert.AreEqual(0, progress.Wallet);
            Assert.AreEqual(0, progress.LifetimeKm);
            Assert.AreEqual(0, progress.BestSpeedKmh);
            Assert.IsTrue(progress.TutorialDone);
            Assert.AreEqual("spark", progress.SelectedCar.Id);
            CollectionAssert.AreEqual(new[] { "spark" }, progress.Data.ownedCars);
            Assert.IsNotNull(progress.Data.ownedPaints);
            Assert.IsEmpty(progress.Data.paintChoices);
            Assert.AreEqual(CarCatalog.FindCar("spark").DefaultPaintId, progress.SelectedPaint.Id);
            Assert.AreEqual("", progress.Language);
        }

        [Test]
        public void SaveWithoutCarsGoesBackToTheTutorial()
        {
            var progress = new PlayerProgress(new SaveData { tutorialDone = true, selectedCarId = "spark", wallet = 42 });
            Assert.IsFalse(progress.TutorialDone);
            Assert.IsNull(progress.SelectedCar);
            Assert.AreEqual(42, progress.Wallet);
        }
    }
}
