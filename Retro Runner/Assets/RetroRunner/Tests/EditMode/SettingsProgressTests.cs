using System;
using System.IO;
using NUnit.Framework;
using RetroRunner.Progression;

namespace RetroRunner.Tests
{
    /// <summary>Opções (janela e volumes), estatísticas novas e save versão 3.</summary>
    public class SettingsProgressTests
    {
        static PlayerProgress Started()
        {
            var progress = new PlayerProgress();
            Assert.IsTrue(progress.ChooseFirstCar("spark"));
            progress.MarkSaved();
            return progress;
        }

        [Test]
        public void NewGameStartsWithDefaultOptions()
        {
            var progress = new PlayerProgress();
            Assert.AreEqual(GameSettings.DefaultWindowScale, progress.WindowScale);
            Assert.IsFalse(progress.AlwaysOnTop);
            Assert.IsFalse(progress.Borderless);
            Assert.AreEqual(GameSettings.DefaultVolumeMaster, progress.Volume(VolumeChannel.Master));
            Assert.AreEqual(GameSettings.DefaultVolumeEngine, progress.Volume(VolumeChannel.Engine));
            Assert.AreEqual(GameSettings.DefaultVolumeEffects, progress.Volume(VolumeChannel.Effects));
            Assert.AreEqual(0, progress.BoostCount);
        }

        [Test]
        public void WindowScaleSnapsToTheOfferedSizes()
        {
            CollectionAssert.Contains(GameSettings.WindowScales, GameSettings.DefaultWindowScale);
            Assert.AreEqual(75, GameSettings.SnapWindowScale(10));
            Assert.AreEqual(100, GameSettings.SnapWindowScale(110));
            Assert.AreEqual(125, GameSettings.SnapWindowScale(120));
            Assert.AreEqual(150, GameSettings.SnapWindowScale(900));

            var progress = Started();
            progress.SetWindowScale(140);
            Assert.AreEqual(150, progress.WindowScale);
        }

        [Test]
        public void VolumesAreClampedAndIndependent()
        {
            var progress = Started();
            progress.SetVolume(VolumeChannel.Engine, 150);
            progress.SetVolume(VolumeChannel.Effects, -20);
            progress.SetVolume(VolumeChannel.Master, 35);

            Assert.AreEqual(100, progress.Volume(VolumeChannel.Engine));
            Assert.AreEqual(0, progress.Volume(VolumeChannel.Effects));
            Assert.AreEqual(35, progress.Volume(VolumeChannel.Master));
        }

        [Test]
        public void OptionsRaiseSettingsChangedOnlyWhenSomethingChanges()
        {
            var progress = Started();
            int settings = 0, changed = 0;
            progress.SettingsChanged += () => settings++;
            progress.Changed += () => changed++;

            progress.SetBorderless(true);
            progress.SetBorderless(true);
            progress.SetAlwaysOnTop(true);
            progress.SetWindowScale(progress.WindowScale);
            progress.SetVolume(VolumeChannel.Master, 10);
            progress.SetVolume(VolumeChannel.Master, 10);

            Assert.AreEqual(3, settings);
            Assert.AreEqual(0, changed, "opções não disparam Changed (que salva e remonta o carro)");
            Assert.IsTrue(progress.IsDirty);
        }

        [Test]
        public void BoostsCountOnlyAfterTheTutorial()
        {
            var fresh = new PlayerProgress();
            fresh.RecordBoost();
            Assert.AreEqual(0, fresh.BoostCount);

            var progress = Started();
            progress.RecordBoost();
            progress.RecordBoost();
            Assert.AreEqual(2, progress.BoostCount);
            Assert.IsTrue(progress.IsDirty);
        }

        [Test]
        public void OwnedItemCountIgnoresDefaultsAndOtherSlots()
        {
            var progress = Started();
            progress.AddPoints(100_000);
            progress.BuyItem("underglow.cyan");
            progress.BuyItem("spoiler.wing");
            progress.BuyItem("scenery.forest");

            Assert.AreEqual(2, progress.OwnedItemCount(ItemCatalog.CarSlots));
            Assert.AreEqual(1, progress.OwnedItemCount(ItemCatalog.LightSlots));
            Assert.AreEqual(1, progress.OwnedItemCount(new[] { ItemSlot.Scenery }));
        }

        [Test]
        public void BrokenOptionValuesAreFixed()
        {
            var data = new SaveData { windowScale = 333, volumeMaster = 900, volumeEngine = -5, boostCount = -3 };
            var progress = new PlayerProgress(data);

            Assert.AreEqual(150, progress.WindowScale);
            Assert.AreEqual(100, progress.Volume(VolumeChannel.Master));
            Assert.AreEqual(0, progress.Volume(VolumeChannel.Engine));
            Assert.AreEqual(0, progress.BoostCount);
        }

        [Test]
        public void VersionTwoSaveOpensWithDefaultOptions()
        {
            string folder = Path.Combine(Path.GetTempPath(), "RetroRunnerTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                // Save gravado pela fase 3 (versão 2): sem opções nem turbos.
                File.WriteAllText(Path.Combine(folder, SaveStore.FileName),
                    "{\"version\":2,\"wallet\":500,\"tutorialDone\":true,\"selectedCarId\":\"spark\",\"ownedCars\":[\"spark\"]," +
                    "\"ownedItems\":[\"scenery.coast\"],\"sceneryId\":\"coast\",\"timeOfDay\":\"night\",\"language\":\"en\"}");

                var progress = new PlayerProgress(new SaveStore(folder).Load(out var source));
                Assert.AreEqual(SaveSource.Main, source);
                Assert.AreEqual(SaveData.CurrentVersion, progress.Data.version);
                Assert.AreEqual("coast", progress.SelectedScenery.Id);
                Assert.AreEqual(TimeOfDayMode.Night, progress.TimeOfDay);
                Assert.AreEqual(GameSettings.DefaultWindowScale, progress.WindowScale);
                Assert.IsFalse(progress.Borderless);
                Assert.IsFalse(progress.AlwaysOnTop);
                Assert.AreEqual(GameSettings.DefaultVolumeMaster, progress.Volume(VolumeChannel.Master));
                Assert.AreEqual(GameSettings.DefaultVolumeEngine, progress.Volume(VolumeChannel.Engine));
                Assert.AreEqual(GameSettings.DefaultVolumeEffects, progress.Volume(VolumeChannel.Effects));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void OptionsSurviveASave()
        {
            string folder = Path.Combine(Path.GetTempPath(), "RetroRunnerTests_" + Guid.NewGuid().ToString("N"));
            try
            {
                var progress = Started();
                progress.SetWindowScale(125);
                progress.SetBorderless(true);
                progress.SetAlwaysOnTop(true);
                progress.SetVolume(VolumeChannel.Engine, 0);
                progress.RecordBoost();

                Assert.IsTrue(new SaveStore(folder).Save(progress.Data));
                var loaded = new PlayerProgress(new SaveStore(folder).Load(out _));

                Assert.AreEqual(125, loaded.WindowScale);
                Assert.IsTrue(loaded.Borderless);
                Assert.IsTrue(loaded.AlwaysOnTop);
                Assert.AreEqual(0, loaded.Volume(VolumeChannel.Engine));
                Assert.AreEqual(GameSettings.DefaultVolumeMaster, loaded.Volume(VolumeChannel.Master));
                Assert.AreEqual(1, loaded.BoostCount);
            }
            finally
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
            }
        }
    }
}
