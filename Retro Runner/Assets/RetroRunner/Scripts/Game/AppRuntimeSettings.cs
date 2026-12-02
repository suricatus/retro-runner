using UnityEngine;

namespace RetroRunner.Game
{
    /// <summary>
    /// Ajustes para um jogo que fica aberto por horas ao lado do trabalho: continua rodando
    /// sem foco e limita o FPS (menor ainda quando a janela não está em foco).
    /// As configurações persistentes (janela pequena, redimensionável, rodar em segundo plano)
    /// ficam no menu Retro Runner > Aplicar configurações do projeto.
    /// </summary>
    public static class AppRuntimeSettings
    {
        public const int FocusedFrameRate = 60;
        public const int BackgroundFrameRate = 30;

        public static void Apply()
        {
            Application.runInBackground = true;
            SetFocused(Application.isFocused);
        }

        public static void SetFocused(bool focused)
        {
            Application.targetFrameRate = focused ? FocusedFrameRate : BackgroundFrameRate;
        }
    }
}
