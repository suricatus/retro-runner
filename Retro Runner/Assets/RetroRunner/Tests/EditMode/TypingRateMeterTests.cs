using NUnit.Framework;
using RetroRunner.Typing;

namespace RetroRunner.Tests
{
    public class TypingRateMeterTests
    {
        /// <summary>Simula digitação constante, distribuindo teclas inteiras pelos quadros.</summary>
        static void Type(TypingRateMeter meter, double keysPerSecond, double seconds, double fps)
        {
            double dt = 1.0 / fps;
            double carry = 0;
            int frames = (int)(seconds * fps);
            for (int i = 0; i < frames; i++)
            {
                carry += keysPerSecond * dt;
                int keys = (int)carry;
                carry -= keys;
                meter.Tick(keys, dt);
            }
        }

        [Test]
        public void ConvergesToConstantTypingRate()
        {
            var meter = new TypingRateMeter();
            Type(meter, 5, 20, 60);
            Assert.AreEqual(5.0, meter.KeysPerSecond, 0.5);
        }

        /// <summary>Média do ritmo medido ao longo do tempo (cada tecla causa um pequeno "dente").</summary>
        static double AverageRate(double keysPerSecond, double fps)
        {
            var meter = new TypingRateMeter();
            Type(meter, keysPerSecond, 10, fps);
            double dt = 1.0 / fps;
            double carry = 0, sum = 0;
            int frames = (int)(10 * fps);
            for (int i = 0; i < frames; i++)
            {
                carry += keysPerSecond * dt;
                int keys = (int)carry;
                carry -= keys;
                meter.Tick(keys, dt);
                sum += meter.KeysPerSecond;
            }
            return sum / frames;
        }

        [Test]
        public void IsFrameRateIndependent()
        {
            Assert.AreEqual(AverageRate(6, 20), AverageRate(6, 144), 0.3);
        }

        [Test]
        public void DecaysWhenTypingStops()
        {
            var meter = new TypingRateMeter();
            Type(meter, 5, 20, 60);
            Type(meter, 0, 5, 60);
            Assert.Less(meter.KeysPerSecond, 0.3);
        }

        [Test]
        public void IsCappedAtMaximum()
        {
            var meter = new TypingRateMeter(maxKeysPerSecond: 15);
            meter.Tick(1000, 0.016);
            Assert.LessOrEqual(meter.KeysPerSecond, 15.0);
        }

        [Test]
        public void IgnoresNegativeInput()
        {
            var meter = new TypingRateMeter();
            meter.Tick(-10, -1);
            Assert.AreEqual(0.0, meter.KeysPerSecond, 1e-9);
            Assert.AreEqual(0L, meter.TotalKeystrokes);
        }

        [Test]
        public void CountsTotalKeystrokes()
        {
            var meter = new TypingRateMeter();
            meter.Tick(3, 0.1);
            meter.Tick(4, 0.1);
            Assert.AreEqual(7L, meter.TotalKeystrokes);
        }
    }
}
