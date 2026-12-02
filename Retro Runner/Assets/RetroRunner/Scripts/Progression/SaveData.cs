using System;
using System.Collections.Generic;

namespace RetroRunner.Progression
{
    /// <summary>
    /// Tudo o que é salvo em disco (JSON). Só guarda totais e escolhas, nunca as teclas.
    /// Ao mudar o formato, aumente <see cref="CurrentVersion"/> e trate a versão antiga em
    /// <see cref="PlayerProgress.Sanitize"/>.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        /// <summary>Pontos disponíveis para gastar.</summary>
        public double wallet;

        public double lifetimePoints;
        public double lifetimeKm;
        public long lifetimeKeystrokes;
        public double bestSpeedKmh;
        public double playSeconds;

        public bool tutorialDone;
        public string selectedCarId = "";
        public List<string> ownedCars = new List<string>();
        public List<string> ownedPaints = new List<string>();

        /// <summary>Cor escolhida para cada carro (sem registro = cor de fábrica).</summary>
        public List<PaintChoice> paintChoices = new List<PaintChoice>();

        /// <summary>Código do idioma ("pt-BR", "en"). Vazio = idioma do sistema.</summary>
        public string language = "";

        public long savedAtUnixSeconds;
    }

    [Serializable]
    public sealed class PaintChoice
    {
        public string carId;
        public string paintId;
    }
}
