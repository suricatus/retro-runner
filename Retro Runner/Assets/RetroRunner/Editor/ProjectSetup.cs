using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace RetroRunner.Editor
{
    /// <summary>
    /// Configurações de Player que um jogo idle precisa. Fica num menu para qualquer pessoa
    /// do time poder reaplicar.
    /// </summary>
    public static class ProjectSetup
    {
        public const string CompanyName = "Suricatus Games";
        public const string ProductName = "Retro Runner";
        public const string ApplicationId = "com.SuricatusGames.RetroRunner";
        public const int WindowWidth = 640;
        public const int WindowHeight = 400;

        [MenuItem("Retro Runner/Aplicar configurações do projeto")]
        public static void Apply()
        {
            // A empresa e o produto definem a pasta do save:
            // %USERPROFILE%\AppData\LocalLow\Suricatus Games\Retro Runner
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, ApplicationId);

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
            Debug.Log($"[RetroRunner] Configurações do projeto aplicadas: {CompanyName} / {ProductName}, " +
                      $"rodar em segundo plano, janela {WindowWidth}x{WindowHeight} redimensionável, instância única.");
        }
    }
}
