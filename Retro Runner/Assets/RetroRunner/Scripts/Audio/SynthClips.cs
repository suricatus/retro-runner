using System;

namespace RetroRunner.Audio
{
    /// <summary>
    /// Sons provisórios gerados por código, como a arte de cubos: motor, clique, compra e
    /// turbo. C# puro (devolve as amostras), para dar para testar. Um arquivo de áudio em
    /// Resources/Audio/&lt;nome&gt; substitui o som gerado (ver <see cref="GameAudio"/>).
    /// </summary>
    public static class SynthClips
    {
        public const int SampleRate = 44100;

        /// <summary>Frequência base do motor em marcha lenta (o tom sobe com a velocidade).</summary>
        public const int EngineBaseHz = 50;

        const double Tau = Math.PI * 2;

        /// <summary>
        /// 1 s de motor que emenda sem estalo em loop: todas as frequências são inteiras, então
        /// cada uma completa um número inteiro de ciclos em 1 s.
        /// </summary>
        public static float[] Engine()
        {
            var samples = new float[SampleRate];
            var random = new Random(7);

            // Ronco: harmônicos da frequência base.
            double[] amplitudes = { 1.0, 0.55, 0.35, 0.22, 0.12, 0.08 };
            var phases = new double[amplitudes.Length];
            for (int h = 0; h < phases.Length; h++)
                phases[h] = random.NextDouble() * Tau;

            // Aspereza: parciais fracas em frequências inteiras espalhadas (soa como ruído, mas emenda).
            const int roughCount = 40;
            var roughHz = new int[roughCount];
            var roughPhase = new double[roughCount];
            for (int k = 0; k < roughCount; k++)
            {
                roughHz[k] = 90 + random.Next(610);
                roughPhase[k] = random.NextDouble() * Tau;
            }

            for (int i = 0; i < samples.Length; i++)
            {
                double t = i / (double)SampleRate;
                double tone = 0;
                for (int h = 0; h < amplitudes.Length; h++)
                    tone += amplitudes[h] * Math.Sin(Tau * EngineBaseHz * (h + 1) * t + phases[h]);

                // Pulsos das explosões, na metade da frequência base.
                double pulse = 0.7 + 0.3 * Math.Sin(Tau * (EngineBaseHz / 2) * t);

                double rough = 0;
                for (int k = 0; k < roughCount; k++)
                    rough += Math.Sin(Tau * roughHz[k] * t + roughPhase[k]);

                samples[i] = (float)(tone * pulse + rough * 0.035);
            }

            Normalize(samples, 0.8f);
            return samples;
        }

        /// <summary>Clique curto dos botões do menu.</summary>
        public static float[] Click()
        {
            var samples = new float[(int)(SampleRate * 0.05)];
            for (int i = 0; i < samples.Length; i++)
            {
                double t = i / (double)SampleRate;
                double envelope = Math.Min(1, t / 0.001) * Math.Exp(-t / 0.009);
                samples[i] = (float)(envelope * (0.75 * Math.Sin(Tau * 1500 * t) + 0.25 * Math.Sin(Tau * 3000 * t)));
            }

            Normalize(samples, 0.6f);
            return samples;
        }

        /// <summary>Arpejo subindo (lá maior) para uma compra.</summary>
        public static float[] Purchase()
        {
            double[] notesHz = { 880.0, 1108.73, 1318.51, 1760.0 };
            const double step = 0.085;
            const double decay = 0.16;
            var samples = new float[(int)(SampleRate * (step * (notesHz.Length - 1) + decay * 5))];

            for (int n = 0; n < notesHz.Length; n++)
            {
                int start = (int)(n * step * SampleRate);
                for (int i = start; i < samples.Length; i++)
                {
                    double t = (i - start) / (double)SampleRate;
                    double envelope = Math.Min(1, t / 0.004) * Math.Exp(-t / decay);
                    double phase = Tau * notesHz[n] * t;
                    samples[i] += (float)(envelope * (Math.Sin(phase) + 0.25 * Math.Sin(3 * phase)));
                }
            }

            Normalize(samples, 0.7f);
            return samples;
        }

        /// <summary>Turbo: um sopro de ruído que vai abrindo, com um tom subindo junto.</summary>
        public static float[] Boost()
        {
            const double duration = 0.9;
            var samples = new float[(int)(SampleRate * duration)];
            var random = new Random(11);
            double filtered = 0;
            double sweepPhase = 0;

            for (int i = 0; i < samples.Length; i++)
            {
                double t = i / (double)SampleRate;
                double progress = t / duration;

                // Ruído num filtro passa-baixa de um polo, com o corte subindo de 300 Hz a 3,5 kHz.
                double cutoff = 300 + 3200 * progress;
                double alpha = 1 - Math.Exp(-Tau * cutoff / SampleRate);
                filtered += alpha * (random.NextDouble() * 2 - 1 - filtered);

                double sweepHz = 120 * Math.Pow(4, progress);
                sweepPhase += Tau * sweepHz / SampleRate;

                double envelope = Math.Min(1, t / 0.03) * (progress < 0.55 ? 1 : Math.Max(0, 1 - (progress - 0.55) / 0.45));
                samples[i] = (float)(envelope * (filtered * 1.6 + 0.35 * Math.Sin(sweepPhase)));
            }

            Normalize(samples, 0.7f);
            return samples;
        }

        /// <summary>Ajusta o volume para o pico ficar em <paramref name="peak"/>.</summary>
        static void Normalize(float[] samples, float peak)
        {
            float max = 0;
            foreach (float s in samples)
                max = Math.Max(max, Math.Abs(s));
            if (max <= 0)
                return;

            float gain = peak / max;
            for (int i = 0; i < samples.Length; i++)
                samples[i] *= gain;
        }
    }
}
