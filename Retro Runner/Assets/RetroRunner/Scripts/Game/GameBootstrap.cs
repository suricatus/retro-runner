using UnityEngine;

namespace RetroRunner.Game
{
    /// <summary>
    /// Protótipo: ao apertar Play em qualquer cena, cria o jogo se a cena ainda não tiver um
    /// <see cref="RetroRunnerGame"/>. Quando existir a cena principal com prefabs, este
    /// bootstrap pode ser removido.
    /// </summary>
    static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void CreateGameIfMissing()
        {
            if (Object.FindAnyObjectByType<RetroRunnerGame>() != null)
                return;

            new GameObject("RetroRunnerGame").AddComponent<RetroRunnerGame>();
        }
    }
}
