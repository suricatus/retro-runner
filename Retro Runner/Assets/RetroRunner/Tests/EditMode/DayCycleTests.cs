using NUnit.Framework;
using RetroRunner.Progression;
using RetroRunner.World;

namespace RetroRunner.Tests
{
    public class DayCycleTests
    {
        static void AssertSample(double hour, TimePreset from, TimePreset to, float t)
        {
            DayCycle.Sample(hour, out var actualFrom, out var actualTo, out float actualT);
            Assert.AreEqual(from, actualFrom, $"{hour} h (de)");
            Assert.AreEqual(to, actualTo, $"{hour} h (para)");
            Assert.AreEqual(t, actualT, 1e-4, $"{hour} h (peso)");
        }

        [Test]
        public void ClockHoursMapToTheRightLook()
        {
            AssertSample(12, TimePreset.Day, TimePreset.Day, 0);
            AssertSample(2, TimePreset.Night, TimePreset.Night, 0);
            AssertSample(23.5, TimePreset.Night, TimePreset.Night, 0);
            AssertSample(18.5, TimePreset.Dusk, TimePreset.Night, 0); // entardecer pleno
            AssertSample(17.75, TimePreset.Day, TimePreset.Dusk, 0.5f);
            AssertSample(19.25, TimePreset.Dusk, TimePreset.Night, 0.5f);
            AssertSample(6.5, TimePreset.Dusk, TimePreset.Day, 0);    // amanhecer
            AssertSample(5.75, TimePreset.Night, TimePreset.Dusk, 0.5f);
        }

        [Test]
        public void HoursOutsideTheDayWrapAround()
        {
            AssertSample(26, TimePreset.Night, TimePreset.Night, 0);  // 2 h
            AssertSample(-12, TimePreset.Day, TimePreset.Day, 0);     // 12 h
            AssertSample(double.NaN, TimePreset.Day, TimePreset.Day, 0);
        }

        [Test]
        public void FixedModesIgnoreTheClock()
        {
            var look = new TimeLook();
            DayCycle.Evaluate(TimeOfDayMode.Night, 12, look);
            Assert.AreEqual(1f, look.lights, 1e-4);
            Assert.AreEqual(1f, look.stars, 1e-4);

            DayCycle.Evaluate(TimeOfDayMode.Day, 2, look);
            Assert.AreEqual(0f, look.lights, 1e-4);

            Assert.IsNull(DayCycle.FixedPreset(TimeOfDayMode.Auto));
            DayCycle.Evaluate(TimeOfDayMode.Auto, 2, look);
            Assert.AreEqual(1f, look.lights, 1e-4);
            DayCycle.Evaluate(TimeOfDayMode.Auto, 13, look);
            Assert.AreEqual(0f, look.lights, 1e-4);
        }

        [Test]
        public void BlendMixesEveryValue()
        {
            var day = TimeLook.Day();
            var night = TimeLook.Night();
            var mix = new TimeLook();
            TimeLook.Blend(day, night, 0.5f, mix);

            Assert.AreEqual(0.5f, mix.lights, 1e-4);
            Assert.AreEqual((day.sunIntensity + night.sunIntensity) / 2f, mix.sunIntensity, 1e-4);
            Assert.AreEqual((day.fogEnd + night.fogEnd) / 2f, mix.fogEnd, 1e-4);
            Assert.AreEqual((day.skyTop.b + night.skyTop.b) / 2f, mix.skyTop.b, 1e-4);

            // Misturar no próprio objeto (como o jogo faz a cada quadro) também funciona.
            TimeLook.Blend(mix, night, 1f, mix);
            Assert.AreEqual(1f, mix.lights, 1e-4);
        }

        [Test]
        public void NightIsDarkerThanDuskWhichIsDarkerThanDay()
        {
            var day = TimeLook.Day();
            var dusk = TimeLook.Dusk();
            var night = TimeLook.Night();

            Assert.Greater(day.sunIntensity, dusk.sunIntensity);
            Assert.Greater(dusk.sunIntensity, night.sunIntensity);
            Assert.Greater(day.ambient.grayscale, dusk.ambient.grayscale);
            Assert.Greater(dusk.ambient.grayscale, night.ambient.grayscale);
            Assert.Less(day.lights, dusk.lights);
            Assert.Less(dusk.lights, night.lights);
            Assert.Less(night.sunElevation, 0f, "à noite o sol fica abaixo do horizonte");
        }
    }
}
