using System;
using System.IO;
using NUnit.Framework;
using RetroRunner.Progression;

namespace RetroRunner.Tests
{
    /// <summary>Itens de Luz, Acessórios e Mundo; horário; save versão 2.</summary>
    public class ItemProgressTests
    {
        static PlayerProgress Started(string carId = "spark", double points = 0)
        {
            var progress = new PlayerProgress();
            Assert.IsTrue(progress.ChooseFirstCar(carId));
            if (points > 0)
                progress.AddPoints(points);
            progress.MarkSaved();
            return progress;
        }

        [Test]
        public void DefaultsAreFreeAndInUse()
        {
            var progress = Started();
            var car = progress.SelectedCar;
            foreach (var slot in ItemCatalog.CarSlots)
            {
                var item = progress.ItemFor(car, slot);
                Assert.AreSame(ItemCatalog.DefaultFor(slot), item);
                Assert.IsTrue(progress.OwnsItem(item));
                Assert.IsTrue(progress.IsInUse(item));
            }

            Assert.AreEqual("city", progress.SelectedScenery.Id);
            Assert.AreEqual(TimeOfDayMode.Auto, progress.TimeOfDay);
            Assert.AreEqual(PurchaseResult.AlreadyOwned, progress.BuyItem("spoiler.stock"));
        }

        [Test]
        public void BuyingAPartPaysAndPutsItOnTheCurrentCar()
        {
            var progress = Started(points: 10_000);
            int changes = 0;
            progress.Changed += () => changes++;

            Assert.AreEqual(PurchaseResult.Purchased, progress.BuyItem("spoiler.wing"));
            Assert.AreEqual(6_000, progress.WalletPoints);
            Assert.IsTrue(progress.OwnsItem(ItemCatalog.Find("spoiler.wing")));
            Assert.AreEqual("wing", progress.ItemFor(progress.SelectedCar, ItemSlot.Spoiler).Id);
            Assert.AreEqual("wing", progress.LoadoutFor(progress.SelectedCar)[ItemSlot.Spoiler].Id);
            Assert.AreEqual(1, changes);
            Assert.IsTrue(progress.IsDirty);

            Assert.AreEqual(PurchaseResult.AlreadyOwned, progress.BuyItem("spoiler.wing"));
            Assert.AreEqual(6_000, progress.WalletPoints);
        }

        [Test]
        public void PurchasesNeedPointsAndAStartedGame()
        {
            var fresh = new PlayerProgress();
            fresh.AddPoints(50_000);
            Assert.AreEqual(PurchaseResult.NotAllowed, fresh.BuyItem("underglow.cyan"));

            var progress = Started(points: 1_000);
            Assert.AreEqual(PurchaseResult.NotEnoughPoints, progress.BuyItem("underglow.cyan"));
            Assert.AreEqual(PurchaseResult.NotAllowed, progress.BuyItem("underglow.nope"));
            Assert.IsFalse(progress.ApplyItem("underglow.cyan"), "não dá para usar sem comprar");
            Assert.AreEqual(1_000, progress.WalletPoints);
        }

        [Test]
        public void EachCarKeepsItsOwnPartsAndOwnedPartsAreFreeOnOtherCars()
        {
            var progress = Started(points: 40_000);
            progress.BuyItem("underglow.pink");
            Assert.AreEqual(PurchaseResult.Purchased, progress.BuyCar("bolt"));

            var spark = CarCatalog.FindCar("spark");
            var bolt = CarCatalog.FindCar("bolt");
            Assert.AreEqual("pink", progress.ItemFor(spark, ItemSlot.Underglow).Id);
            Assert.AreEqual("none", progress.ItemFor(bolt, ItemSlot.Underglow).Id, "carro novo vem original");

            long wallet = progress.WalletPoints;
            Assert.IsTrue(progress.ApplyItem("underglow.pink"));
            Assert.AreEqual(wallet, progress.WalletPoints, "peça já comprada não custa de novo");
            Assert.AreEqual("pink", progress.ItemFor(bolt, ItemSlot.Underglow).Id);

            Assert.IsTrue(progress.ApplyItem("underglow.none"));
            Assert.AreEqual("none", progress.ItemFor(bolt, ItemSlot.Underglow).Id);
            Assert.AreEqual("pink", progress.ItemFor(spark, ItemSlot.Underglow).Id);
        }

        [Test]
        public void SceneryIsBoughtOnceForTheWholeGame()
        {
            var progress = Started(points: 30_000);
            Assert.AreEqual(PurchaseResult.Purchased, progress.BuyItem("scenery.coast"));
            Assert.AreEqual("coast", progress.SelectedScenery.Id);
            Assert.AreEqual(10_000, progress.WalletPoints);

            progress.AddPoints(20_000);
            progress.BuyCar("bolt");
            Assert.AreEqual("coast", progress.SelectedScenery.Id, "o cenário não depende do carro");

            Assert.IsTrue(progress.ApplyItem("scenery.city"));
            Assert.AreEqual("city", progress.SelectedScenery.Id);
            Assert.IsTrue(progress.ApplyItem("scenery.coast"));
            Assert.IsFalse(progress.ApplyItem("scenery.neon"));
            Assert.AreEqual("coast", progress.SelectedScenery.Id);
        }

        [Test]
        public void TimeOfDayIsFreeAndRaisesChangedOnlyWhenItChanges()
        {
            var progress = Started();
            int changes = 0;
            progress.Changed += () => changes++;

            progress.SetTimeOfDay(TimeOfDayMode.Night);
            progress.SetTimeOfDay(TimeOfDayMode.Night);
            Assert.AreEqual(TimeOfDayMode.Night, progress.TimeOfDay);
            Assert.AreEqual("night", progress.Data.timeOfDay);
            Assert.AreEqual(1, changes);
            Assert.AreEqual(0, progress.WalletPoints);

            progress.SetTimeOfDay(TimeOfDayMode.Auto);
            Assert.AreEqual("auto", progress.Data.timeOfDay);
        }

        [Test]
        public void SanitizeDropsUnknownAndUnpaidChoices()
        {
            var data = new SaveData
            {
                tutorialDone = true,
                selectedCarId = "spark",
                ownedCars = { "spark" },
                ownedItems = { "spoiler.wing", "spoiler.wing", "spoiler.stock", "wheels.nope", null },
                itemChoices =
                {
                    new ItemChoice { carId = "spark", itemKey = "spoiler.wing" },
                    new ItemChoice { carId = "spark", itemKey = "spoiler.gt" },        // repetiu a vaga
                    new ItemChoice { carId = "spark", itemKey = "exhaust.quad" },      // não comprado
                    new ItemChoice { carId = "ghost", itemKey = "spoiler.wing" },      // carro inexistente
                    new ItemChoice { carId = "spark", itemKey = "scenery.city" },      // não é peça
                    null,
                },
                timeOfDay = "midnight",
                sceneryId = "desert", // não comprado
            };

            var progress = new PlayerProgress(data);
            CollectionAssert.AreEqual(new[] { "spoiler.wing" }, progress.Data.ownedItems);
            Assert.AreEqual(1, progress.Data.itemChoices.Count);
            Assert.AreEqual("wing", progress.ItemFor(progress.SelectedCar, ItemSlot.Spoiler).Id);
            Assert.AreEqual("stock", progress.ItemFor(progress.SelectedCar, ItemSlot.Exhaust).Id);
            Assert.AreEqual(TimeOfDayMode.Auto, progress.TimeOfDay);
            Assert.AreEqual("city", progress.SelectedScenery.Id);
        }

        [Test]
        public void VersionOneSaveOpensWithTheNewFieldsEmpty()
        {
            string folder = Path.Combine(Path.GetTempPath(), "RetroRunnerTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                // Save gravado pela fase 2 (versão 1): sem itens, horário nem cenário.
                File.WriteAllText(Path.Combine(folder, SaveStore.FileName),
                    "{\"version\":1,\"wallet\":1234.5,\"lifetimePoints\":5000,\"lifetimeKm\":400,\"lifetimeKeystrokes\":9000," +
                    "\"bestSpeedKmh\":210,\"playSeconds\":3600,\"tutorialDone\":true,\"selectedCarId\":\"thunder\"," +
                    "\"ownedCars\":[\"thunder\"],\"ownedPaints\":[\"gold\"],\"paintChoices\":[{\"carId\":\"thunder\",\"paintId\":\"gold\"}]," +
                    "\"language\":\"en\",\"savedAtUnixSeconds\":1700000000}");

                var progress = new PlayerProgress(new SaveStore(folder).Load(out var source));
                Assert.AreEqual(SaveSource.Main, source);
                Assert.AreEqual(SaveData.CurrentVersion, progress.Data.version);
                Assert.AreEqual(1234, progress.WalletPoints);
                Assert.AreEqual("thunder", progress.SelectedCar.Id);
                Assert.AreEqual("gold", progress.SelectedPaint.Id);
                Assert.AreEqual("en", progress.Language);
                Assert.IsEmpty(progress.Data.ownedItems);
                Assert.IsEmpty(progress.Data.itemChoices);
                Assert.AreEqual(TimeOfDayMode.Auto, progress.TimeOfDay);
                Assert.AreEqual("city", progress.SelectedScenery.Id);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void ItemsAndWorldChoicesSurviveASave()
        {
            string folder = Path.Combine(Path.GetTempPath(), "RetroRunnerTests_" + Guid.NewGuid().ToString("N"));
            try
            {
                var progress = Started("buffalo", 60_000);
                progress.BuyItem("headlights.popup");
                progress.BuyItem("underglow.rainbow");
                progress.BuyItem("scenery.neon");
                progress.SetTimeOfDay(TimeOfDayMode.Dusk);

                var store = new SaveStore(folder);
                Assert.IsTrue(store.Save(progress.Data));

                var loaded = new PlayerProgress(new SaveStore(folder).Load(out _));
                var car = loaded.SelectedCar;
                Assert.AreEqual("popup", loaded.ItemFor(car, ItemSlot.Headlights).Id);
                Assert.AreEqual("rainbow", loaded.ItemFor(car, ItemSlot.Underglow).Id);
                Assert.AreEqual("neon", loaded.SelectedScenery.Id);
                Assert.AreEqual(TimeOfDayMode.Dusk, loaded.TimeOfDay);
                Assert.AreEqual(progress.WalletPoints, loaded.WalletPoints);
            }
            finally
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
            }
        }
    }
}
