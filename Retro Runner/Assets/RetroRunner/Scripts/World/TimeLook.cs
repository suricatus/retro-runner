using RetroRunner.Progression;
using UnityEngine;

namespace RetroRunner.World
{
    /// <summary>Os três horários com visual próprio. O amanhecer usa o visual do entardecer.</summary>
    public enum TimePreset
    {
        Day,
        Dusk,
        Night,
    }

    /// <summary>
    /// Céu, luz, névoa e luzes da cidade de um horário. Os valores intermediários (no modo
    /// automático ou durante a troca) saem de <see cref="Blend"/>.
    /// </summary>
    public sealed class TimeLook
    {
        public Color skyTop;
        public Color skyHorizon;

        /// <summary>Cor da névoa e do céu abaixo do horizonte (o fim da estrada some nela).</summary>
        public Color fog;

        public float fogStart;
        public float fogEnd;
        public Color ambient;

        public Color sunLight;
        public float sunIntensity;

        /// <summary>Inclinação da luz principal, em graus (90 = de cima).</summary>
        public float sunPitch;

        public Color sunDisc;
        public float sunSize;

        /// <summary>Altura do sol desenhado no céu, em graus (negativo = abaixo do horizonte).</summary>
        public float sunElevation;

        public float sunAzimuth;

        /// <summary>Brilho da lua (0 = escondida).</summary>
        public float moon;

        public float stars;

        /// <summary>0 = dia (postes e janelas apagados), 1 = noite (tudo aceso).</summary>
        public float lights;

        /// <summary>Quanto as montanhas do horizonte recebem de luz.</summary>
        public float mountainLight;

        public static TimeLook For(TimePreset preset)
        {
            switch (preset)
            {
                case TimePreset.Day: return Day();
                case TimePreset.Night: return Night();
                default: return Dusk();
            }
        }

        public static TimeLook Day() => new TimeLook
        {
            skyTop = new Color(0.22f, 0.5f, 0.92f),
            skyHorizon = new Color(0.78f, 0.9f, 1f),
            fog = new Color(0.7f, 0.8f, 0.9f),
            fogStart = 60f,
            fogEnd = 280f,
            ambient = new Color(0.62f, 0.66f, 0.76f),
            sunLight = new Color(1f, 0.96f, 0.88f),
            sunIntensity = 1.35f,
            sunPitch = 48f,
            sunDisc = new Color(1f, 0.97f, 0.88f),
            sunSize = 0.05f,
            sunElevation = 30f,
            sunAzimuth = 24f,
            moon = 0f,
            stars = 0f,
            lights = 0f,
            mountainLight = 0.9f,
        };

        public static TimeLook Dusk() => new TimeLook
        {
            skyTop = new Color(0.17f, 0.06f, 0.33f),
            skyHorizon = new Color(1f, 0.42f, 0.36f),
            fog = new Color(0.42f, 0.15f, 0.36f),
            fogStart = 50f,
            fogEnd = 270f, // antes do fim da estrada (~288 m), para os trechos novos surgirem já na névoa
            ambient = new Color(0.4f, 0.3f, 0.5f),
            sunLight = new Color(1f, 0.62f, 0.45f),
            sunIntensity = 1.1f,
            sunPitch = 22f,
            sunDisc = new Color(1f, 0.55f, 0.3f),
            sunSize = 0.16f,
            sunElevation = 3.5f,
            sunAzimuth = 0f,
            moon = 0f,
            stars = 0.25f,
            lights = 0.75f,
            mountainLight = 0.45f,
        };

        public static TimeLook Night() => new TimeLook
        {
            skyTop = new Color(0.01f, 0.01f, 0.05f),
            skyHorizon = new Color(0.1f, 0.07f, 0.24f),
            fog = new Color(0.05f, 0.04f, 0.12f),
            fogStart = 40f,
            fogEnd = 250f,
            ambient = new Color(0.16f, 0.16f, 0.3f),
            sunLight = new Color(0.55f, 0.65f, 1f),
            sunIntensity = 0.35f,
            sunPitch = 40f,
            sunDisc = new Color(1f, 0.45f, 0.25f),
            sunSize = 0.12f,
            sunElevation = -20f,
            sunAzimuth = 0f,
            moon = 1f,
            stars = 1f,
            lights = 1f,
            mountainLight = 0.18f,
        };

        /// <summary>Grava em <paramref name="result"/> a mistura de a (t = 0) e b (t = 1), sem alocar.</summary>
        public static void Blend(TimeLook a, TimeLook b, float t, TimeLook result)
        {
            t = Mathf.Clamp01(t);
            result.skyTop = Color.Lerp(a.skyTop, b.skyTop, t);
            result.skyHorizon = Color.Lerp(a.skyHorizon, b.skyHorizon, t);
            result.fog = Color.Lerp(a.fog, b.fog, t);
            result.fogStart = Mathf.Lerp(a.fogStart, b.fogStart, t);
            result.fogEnd = Mathf.Lerp(a.fogEnd, b.fogEnd, t);
            result.ambient = Color.Lerp(a.ambient, b.ambient, t);
            result.sunLight = Color.Lerp(a.sunLight, b.sunLight, t);
            result.sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t);
            result.sunPitch = Mathf.Lerp(a.sunPitch, b.sunPitch, t);
            result.sunDisc = Color.Lerp(a.sunDisc, b.sunDisc, t);
            result.sunSize = Mathf.Lerp(a.sunSize, b.sunSize, t);
            result.sunElevation = Mathf.Lerp(a.sunElevation, b.sunElevation, t);
            result.sunAzimuth = Mathf.Lerp(a.sunAzimuth, b.sunAzimuth, t);
            result.moon = Mathf.Lerp(a.moon, b.moon, t);
            result.stars = Mathf.Lerp(a.stars, b.stars, t);
            result.lights = Mathf.Lerp(a.lights, b.lights, t);
            result.mountainLight = Mathf.Lerp(a.mountainLight, b.mountainLight, t);
        }

        public void CopyFrom(TimeLook other) => Blend(other, other, 0f, this);
    }

    /// <summary>
    /// Horário automático: segue o relógio do computador, com transições de 1h30 no
    /// amanhecer e no entardecer. C# puro, testado em DayCycleTests.
    /// </summary>
    public static class DayCycle
    {
        // (hora, visual). Entre duas marcas o visual vai de uma para a outra.
        static readonly (double hour, TimePreset preset)[] Keys =
        {
            (0, TimePreset.Night),
            (5, TimePreset.Night),
            (6.5, TimePreset.Dusk), // amanhecer
            (8, TimePreset.Day),
            (17, TimePreset.Day),
            (18.5, TimePreset.Dusk),
            (20, TimePreset.Night),
            (24, TimePreset.Night),
        };

        /// <summary>
        /// Visual na hora dada (0 a 24, com fração; fora disso dá a volta): mistura de
        /// <paramref name="from"/> e <paramref name="to"/> com peso <paramref name="t"/>.
        /// </summary>
        public static void Sample(double hour, out TimePreset from, out TimePreset to, out float t)
        {
            if (double.IsNaN(hour) || double.IsInfinity(hour))
                hour = 12;
            hour %= 24;
            if (hour < 0)
                hour += 24;

            for (int i = 0; i < Keys.Length - 1; i++)
            {
                var a = Keys[i];
                var b = Keys[i + 1];
                if (hour < b.hour)
                {
                    from = a.preset;
                    to = b.preset;
                    t = from == to ? 0f : (float)((hour - a.hour) / (b.hour - a.hour));
                    return;
                }
            }

            from = to = TimePreset.Night;
            t = 0f;
        }

        /// <summary>Visual fixo do modo, ou nulo no automático.</summary>
        public static TimePreset? FixedPreset(TimeOfDayMode mode)
        {
            switch (mode)
            {
                case TimeOfDayMode.Day: return TimePreset.Day;
                case TimeOfDayMode.Dusk: return TimePreset.Dusk;
                case TimeOfDayMode.Night: return TimePreset.Night;
                default: return null;
            }
        }

        /// <summary>Grava em <paramref name="result"/> o visual do modo na hora dada.</summary>
        public static void Evaluate(TimeOfDayMode mode, double hour, TimeLook result)
        {
            var fixedPreset = FixedPreset(mode);
            if (fixedPreset.HasValue)
            {
                result.CopyFrom(Look(fixedPreset.Value));
                return;
            }

            Sample(hour, out var from, out var to, out float t);
            TimeLook.Blend(Look(from), Look(to), t, result);
        }

        static readonly TimeLook[] looks = { TimeLook.Day(), TimeLook.Dusk(), TimeLook.Night() };

        static TimeLook Look(TimePreset preset) => looks[(int)preset];
    }
}
