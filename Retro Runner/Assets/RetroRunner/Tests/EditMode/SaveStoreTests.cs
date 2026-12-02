using System;
using System.IO;
using NUnit.Framework;
using RetroRunner.Progression;

namespace RetroRunner.Tests
{
    public class SaveStoreTests
    {
        string folder;
        SaveStore store;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "RetroRunnerTests_" + Guid.NewGuid().ToString("N"));
            store = new SaveStore(folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }

        static SaveData WithWallet(double wallet) => new SaveData
        {
            wallet = wallet,
            tutorialDone = true,
            selectedCarId = "spark",
            ownedCars = { "spark" },
        };

        [Test]
        public void MissingSaveStartsNew()
        {
            var data = store.Load(out var source);
            Assert.AreEqual(SaveSource.New, source);
            Assert.IsFalse(data.tutorialDone);
        }

        [Test]
        public void SavedProgressLoadsBack()
        {
            var progress = new PlayerProgress();
            progress.ChooseFirstCar("buffalo");
            progress.AddPoints(20_000);
            progress.BuyPaint("gold");
            progress.SetLanguage("en");
            progress.AddEarnings(12.5, 125, 300, 210, 90);

            Assert.IsTrue(store.Save(progress.Data));
            Assert.IsFalse(File.Exists(Path.Combine(folder, SaveStore.TempFileName)));

            var loaded = new PlayerProgress(new SaveStore(folder).Load(out var source));
            Assert.AreEqual(SaveSource.Main, source);
            Assert.AreEqual(progress.Wallet, loaded.Wallet, 1e-9);
            Assert.AreEqual("buffalo", loaded.SelectedCar.Id);
            Assert.AreEqual("gold", loaded.SelectedPaint.Id);
            Assert.AreEqual("en", loaded.Language);
            Assert.AreEqual(300, loaded.LifetimeKeystrokes);
            Assert.AreEqual(210, loaded.BestSpeedKmh, 1e-9);
            Assert.Greater(loaded.Data.savedAtUnixSeconds, 0);
        }

        [Test]
        public void SecondSaveKeepsThePreviousOneAsBackup()
        {
            store.Save(WithWallet(10));
            store.Save(WithWallet(20));

            Assert.IsTrue(File.Exists(store.BackupPath));
            var backup = UnityEngine.JsonUtility.FromJson<SaveData>(File.ReadAllText(store.BackupPath));
            Assert.AreEqual(10, backup.wallet);
            Assert.AreEqual(20, store.Load(out _).wallet);
        }

        [Test]
        public void CorruptSaveFallsBackToBackupAndKeepsIt()
        {
            store.Save(WithWallet(10));
            store.Save(WithWallet(20));
            File.WriteAllText(store.MainPath, "{ \"wallet\": 2");

            var data = store.Load(out var source);
            Assert.AreEqual(SaveSource.Backup, source);
            Assert.AreEqual(10, data.wallet);
            Assert.IsTrue(File.Exists(Path.Combine(folder, SaveStore.CorruptFileName)));

            // O próximo save não pode trocar a cópia boa pelo arquivo corrompido.
            data.wallet = 15;
            store.Save(data);
            Assert.AreEqual(15, store.Load(out source).wallet);
            Assert.AreEqual(SaveSource.Main, source);
            Assert.AreEqual(10, UnityEngine.JsonUtility.FromJson<SaveData>(File.ReadAllText(store.BackupPath)).wallet);
        }

        [Test]
        public void CorruptSaveWithoutBackupStartsNew()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(store.MainPath, "não é json");

            var data = store.Load(out var source);
            Assert.AreEqual(SaveSource.New, source);
            Assert.AreEqual(0, data.wallet);
        }

        [Test]
        public void EmptySaveFileStartsNew()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(store.MainPath, "");
            store.Load(out var source);
            Assert.AreEqual(SaveSource.New, source);
        }

        [Test]
        public void DeleteRemovesSaveAndBackup()
        {
            store.Save(WithWallet(10));
            store.Save(WithWallet(20));
            store.Delete();

            Assert.IsFalse(File.Exists(store.MainPath));
            Assert.IsFalse(File.Exists(store.BackupPath));
            store.Load(out var source);
            Assert.AreEqual(SaveSource.New, source);
        }
    }
}
