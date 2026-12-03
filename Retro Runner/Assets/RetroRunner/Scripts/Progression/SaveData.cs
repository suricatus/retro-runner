using System;
using System.Collections.Generic;

namespace RetroRunner.Progression
{
    /// <summary>
    /// Tudo o que é salvo em disco (JSON). Só guarda totais e escolhas, nunca as teclas.
    /// Ao mudar o formato, aumente <see cref="CurrentVersion"/> e trate a versão antiga em
    /// <see cref="PlayerProgress.Sanitize"/>.
    ///
    /// Versões:
    ///   1  carros, cores, idioma e totais (fase 2)
    ///   2  + itens de Luz, Acessórios e cenários, peças por carro, horário (fase 3).
    ///      Um save da versão 1 abre normalmente: os campos novos começam vazios.
    ///   3  + opções (tamanho e jeito da janela, volumes) e contagem de turbos (fase 4).
    ///      Um save antigo abre com as opções padrão.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 3;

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

        /// <summary>Itens comprados, pela chave (ex.: "spoiler.wing"). Os padrões não entram.</summary>
        public List<string> ownedItems = new List<string>();

        /// <summary>Peça escolhida para cada carro e vaga (sem registro = peça padrão).</summary>
        public List<ItemChoice> itemChoices = new List<ItemChoice>();

        /// <summary>"auto", "day", "dusk" ou "night".</summary>
        public string timeOfDay = "auto";

        /// <summary>Id do cenário em uso (ex.: "city").</summary>
        public string sceneryId = "city";

        /// <summary>Código do idioma ("pt-BR", "en"). Vazio = idioma do sistema.</summary>
        public string language = "";

        /// <summary>Quantas vezes o turbo foi ativado (estatística).</summary>
        public long boostCount;

        // ---------- Opções ----------

        /// <summary>Tamanho da janela em %, sobre 640x400 na escala do Windows (75, 100, 125 ou 150).</summary>
        public int windowScale = GameSettings.DefaultWindowScale;

        public bool alwaysOnTop;
        public bool borderless;

        /// <summary>Volumes de 0 a 100.</summary>
        public int volumeMaster = GameSettings.DefaultVolumeMaster;
        public int volumeEngine = GameSettings.DefaultVolumeEngine;
        public int volumeEffects = GameSettings.DefaultVolumeEffects;

        public long savedAtUnixSeconds;
    }

    [Serializable]
    public sealed class PaintChoice
    {
        public string carId;
        public string paintId;
    }

    [Serializable]
    public sealed class ItemChoice
    {
        public string carId;

        /// <summary>Chave do item (ex.: "underglow.cyan"); a vaga vem junto na chave.</summary>
        public string itemKey;
    }
}
