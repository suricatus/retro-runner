using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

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
        public const string MaterialsFolder = "Assets/RetroRunner/Resources/Materials";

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

            // Sem Alt+Enter para tela cheia: o jogo é uma janela no canto da tela, e voltar da
            // tela cheia desfaria o tamanho, a borda e a posição escolhidos nas Opções.
            PlayerSettings.allowFullscreenSwitch = false;

            // Uma instância só: evita dois jogos disputando o mesmo save.
            PlayerSettings.forceSingleInstance = true;

            // Materiais-modelo das peças provisórias (ver Placeholder): sem eles, o build fica rosa.
            EnsureMaterial("PlaceholderLit", "Universal Render Pipeline/Lit", m => m.SetFloat("_Smoothness", 0.15f));
            EnsureMaterial("PlaceholderUnlit", "Universal Render Pipeline/Unlit", null);

            // A névoa é ligada por código (WorldEnvironment), e a cena não usa névoa: no modo
            // automático o Unity tiraria do build as variantes de névoa linear.
            var graphics = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            graphics.FindProperty("m_FogStripping").intValue = 1; // personalizado
            graphics.FindProperty("m_FogKeepLinear").boolValue = true;
            graphics.FindProperty("m_FogKeepExp").boolValue = false;
            graphics.FindProperty("m_FogKeepExp2").boolValue = false;
            graphics.ApplyModifiedProperties();

            AssetDatabase.SaveAssets();
            Debug.Log($"[RetroRunner] Configurações do projeto aplicadas: {CompanyName} / {ProductName}, " +
                      $"rodar em segundo plano, janela {WindowWidth}x{WindowHeight} redimensionável sem tela cheia, instância única, " +
                      "materiais das peças provisórias e névoa linear no build.");
        }

        static void EnsureMaterial(string name, string shaderName, Action<Material> setup)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                return;

            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"[RetroRunner] Shader {shaderName} não encontrado; o material {name} não foi criado.");
                return;
            }

            if (!AssetDatabase.IsValidFolder(MaterialsFolder))
                AssetDatabase.CreateFolder("Assets/RetroRunner/Resources", "Materials");

            var material = new Material(shader) { name = name };
            setup?.Invoke(material);
            AssetDatabase.CreateAsset(material, path);
        }
    }
}
