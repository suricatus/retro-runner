using System.IO;
using RetroRunner.Progression;
using UnityEditor;
using UnityEngine;

namespace RetroRunner.Editor
{
    /// <summary>Atalhos para o save no Editor (é o mesmo arquivo do jogo compilado).</summary>
    public static class SaveMenu
    {
        [MenuItem("Retro Runner/Save/Abrir pasta do save")]
        public static void OpenFolder()
        {
            string folder = Application.persistentDataPath;
            Directory.CreateDirectory(folder);
            EditorUtility.RevealInFinder(Path.Combine(folder, SaveStore.FileName));
        }

        [MenuItem("Retro Runner/Save/Apagar save (volta ao tutorial)")]
        public static void DeleteSave()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Retro Runner", "Pare o Play antes de apagar o save: o jogo salvaria de novo ao sair.", "OK");
                return;
            }

            var store = new SaveStore(Application.persistentDataPath);
            if (!EditorUtility.DisplayDialog("Apagar save?",
                    $"Apaga carteira, carros e cores comprados em:\n{store.Folder}\n\nNão dá para desfazer.",
                    "Apagar", "Cancelar"))
                return;

            store.Delete();
            Debug.Log($"[RetroRunner] Save apagado em {store.Folder}. O próximo Play começa pelo tutorial.");
        }
    }
}
