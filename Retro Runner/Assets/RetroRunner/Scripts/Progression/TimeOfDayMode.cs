namespace RetroRunner.Progression
{
    /// <summary>Horário escolhido na aba Mundo. Grátis: troca quando quiser.</summary>
    public enum TimeOfDayMode
    {
        /// <summary>Segue o relógio do computador (dia, entardecer e noite de verdade).</summary>
        Auto,
        Day,
        Dusk,
        Night,
    }

    public static class TimeOfDayModes
    {
        public static readonly TimeOfDayMode[] All = { TimeOfDayMode.Auto, TimeOfDayMode.Day, TimeOfDayMode.Dusk, TimeOfDayMode.Night };

        /// <summary>Texto gravado no save.</summary>
        public static string ToId(TimeOfDayMode mode)
        {
            switch (mode)
            {
                case TimeOfDayMode.Day: return "day";
                case TimeOfDayMode.Dusk: return "dusk";
                case TimeOfDayMode.Night: return "night";
                default: return "auto";
            }
        }

        /// <summary>Lê o texto do save. Vazio ou desconhecido vira automático.</summary>
        public static TimeOfDayMode Parse(string id)
        {
            switch (id)
            {
                case "day": return TimeOfDayMode.Day;
                case "dusk": return TimeOfDayMode.Dusk;
                case "night": return TimeOfDayMode.Night;
                default: return TimeOfDayMode.Auto;
            }
        }

        public static string NameKey(TimeOfDayMode mode) => "time." + ToId(mode);
    }
}
