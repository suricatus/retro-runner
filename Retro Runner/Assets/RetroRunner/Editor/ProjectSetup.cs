using UnityEditor;
using UnityEngine;

namespace RetroRunner.Editor
{
    /// <summary>
    /// Configurações de Player que um jogo idle precisa. Fica num menu para qualquer pessoa
    /// do time poder reaplicar.
    /// </summary>
    public static class ProjectSetup
    {
        public const int WindowWidth = 640;
        public const int WindowHeight = 400;

        [MenuItem("Retro Runner/Aplicar configurações do projeto")]
        public static void Apply()
        {
            // Continua rodando (e contando teclas) quando a pessoa está em outro programa.
            PlayerSettings.runInBackground = true;

            // Janela pequena e redimensionável, em vez de tela cheia.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = WindowWidth;
            PlayerSettings.defaultScreenHeight = WindowHeight;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = true;

            // Uma instância só: evita dois jogos disputando o mesmo save.
            PlayerSettings.forceSingleInstance = true;

            AssetDatabase.SaveAssets();
            Debug.Log("[RetroRunner] Configurações do projeto aplicadas: rodar em segundo plano, janela " +
                      $"{WindowWidth}x{WindowHeight} redimensionável, instância única.");
        }
    }
}
