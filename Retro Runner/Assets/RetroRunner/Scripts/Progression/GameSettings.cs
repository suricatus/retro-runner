using System;

namespace RetroRunner.Progression
{
    /// <summary>Um dos controles de volume.</summary>
    public enum VolumeChannel
    {
        Master,
        Engine,
        Effects,
    }

    /// <summary>Valores permitidos e padrões das opções (aba Opções).</summary>
    public static class GameSettings
    {
        /// <summary>Tamanhos de janela oferecidos, em % de 640x400 na escala do Windows.</summary>
        public static readonly int[] WindowScales = { 75, 100, 125, 150 };

        public const int DefaultWindowScale = 100;
        public const int DefaultVolumeMaster = 80;
        public const int DefaultVolumeEngine = 50;
        public const int DefaultVolumeEffects = 80;

        public static readonly VolumeChannel[] VolumeChannels = { VolumeChannel.Master, VolumeChannel.Engine, VolumeChannel.Effects };

        /// <summary>O tamanho permitido mais próximo (empate fica com o menor).</summary>
        public static int SnapWindowScale(int percent)
        {
            int best = WindowScales[0];
            foreach (int scale in WindowScales)
            {
                if (Math.Abs(scale - percent) < Math.Abs(best - percent))
                    best = scale;
            }
            return best;
        }

        public static int ClampVolume(int percent) => Math.Max(0, Math.Min(100, percent));

        public static string VolumeNameKey(VolumeChannel channel)
        {
            switch (channel)
            {
                case VolumeChannel.Engine: return "options.volume.engine";
                case VolumeChannel.Effects: return "options.volume.effects";
                default: return "options.volume.master";
            }
        }
    }
}
