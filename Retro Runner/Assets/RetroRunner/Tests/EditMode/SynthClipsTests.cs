using System;
using NUnit.Framework;
using RetroRunner.Audio;

namespace RetroRunner.Tests
{
    /// <summary>Sons gerados por código: tamanho, sem estouro e o motor emendando em loop.</summary>
    public class SynthClipsTests
    {
        static void AssertClean(float[] samples, double minSeconds, double maxSeconds)
        {
            double seconds = samples.Length / (double)SynthClips.SampleRate;
            Assert.That(seconds, Is.InRange(minSeconds, maxSeconds));

            float peak = 0;
            foreach (float s in samples)
            {
                Assert.IsFalse(float.IsNaN(s) || float.IsInfinity(s));
                peak = Math.Max(peak, Math.Abs(s));
            }
            Assert.That(peak, Is.InRange(0.3f, 1f), "volume normalizado, sem estourar");
        }

        [Test]
        public void EffectsAreShortAndClean()
        {
            AssertClean(SynthClips.Click(), 0.02, 0.1);
            AssertClean(SynthClips.Purchase(), 0.3, 1.5);
            AssertClean(SynthClips.Boost(), 0.5, 1.5);
        }

        [Test]
        public void EngineLoopsWithoutAClick()
        {
            var engine = SynthClips.Engine();
            AssertClean(engine, 0.99, 1.01);

            // O salto da última amostra para a primeira tem que ser do tamanho de um passo comum.
            float largestStep = 0;
            for (int i = 1; i < engine.Length; i++)
                largestStep = Math.Max(largestStep, Math.Abs(engine[i] - engine[i - 1]));
            float wrapStep = Math.Abs(engine[0] - engine[engine.Length - 1]);
            Assert.LessOrEqual(wrapStep, largestStep);
        }

        [Test]
        public void SoundsAreTheSameEveryTime()
        {
            CollectionAssert.AreEqual(SynthClips.Engine(), SynthClips.Engine());
            CollectionAssert.AreEqual(SynthClips.Boost(), SynthClips.Boost());
        }
    }
}
