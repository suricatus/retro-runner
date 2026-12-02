using System;

namespace RetroRunner.Typing
{
    /// <summary>
    /// Fonte de teclas digitadas. Só informa QUANTAS teclas foram pressionadas, nunca QUAIS.
    /// </summary>
    public interface IKeystrokeSource : IDisposable
    {
        /// <summary>True se conta teclas digitadas em outros programas (fora do foco do jogo).</summary>
        bool IsGlobal { get; }

        /// <summary>Começa a contar. Retorna false se não foi possível iniciar.</summary>
        bool Start();

        /// <summary>Retorna as teclas contadas desde a última chamada e zera o contador.</summary>
        int ConsumeKeystrokes();
    }
}
