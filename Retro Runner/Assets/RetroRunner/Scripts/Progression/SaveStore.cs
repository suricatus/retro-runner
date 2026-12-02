using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace RetroRunner.Progression
{
    public enum SaveSource
    {
        /// <summary>Lido do save principal.</summary>
        Main,

        /// <summary>O principal faltava ou estava corrompido; lido da cópia anterior.</summary>
        Backup,

        /// <summary>Nenhum save válido: começa do zero.</summary>
        New,
    }

    /// <summary>
    /// Lê e grava o save em JSON numa pasta (no jogo, Application.persistentDataPath).
    ///
    /// A gravação é segura contra queda no meio: escreve num arquivo temporário e só então
    /// troca pelo principal, guardando o principal anterior como cópia de segurança. Se o
    /// principal estiver corrompido, a leitura usa a cópia.
    /// </summary>
    public sealed class SaveStore
    {
        public const string FileName = "save.json";
        public const string BackupFileName = "save.bak.json";
        public const string TempFileName = "save.tmp";
        public const string CorruptFileName = "save.corrupt.json";

        static readonly Encoding Utf8 = new UTF8Encoding(false);

        public SaveStore(string folder)
        {
            if (string.IsNullOrEmpty(folder))
                throw new ArgumentException("Pasta do save vazia.", nameof(folder));
            Folder = folder;
        }

        public string Folder { get; }
        public string MainPath => Path.Combine(Folder, FileName);
        public string BackupPath => Path.Combine(Folder, BackupFileName);
        string TempPath => Path.Combine(Folder, TempFileName);
        string CorruptPath => Path.Combine(Folder, CorruptFileName);

        public SaveData Load(out SaveSource source)
        {
            bool mainExists = File.Exists(MainPath);
            if (TryRead(MainPath, out var data))
            {
                source = SaveSource.Main;
                return data;
            }

            if (mainExists)
            {
                // Tira o principal corrompido do caminho; senão o próximo save o guardaria
                // como cópia de segurança, no lugar da cópia boa.
                Debug.LogWarning($"[RetroRunner] Save corrompido, usando a cópia de segurança. O arquivo ruim ficou em {CorruptPath}.");
                TryMove(MainPath, CorruptPath);
            }

            if (TryRead(BackupPath, out data))
            {
                source = SaveSource.Backup;
                return data;
            }

            source = SaveSource.New;
            return new SaveData();
        }

        /// <returns>false se não deu para gravar (o erro vai para o console).</returns>
        public bool Save(SaveData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            try
            {
                Directory.CreateDirectory(Folder);
                data.version = SaveData.CurrentVersion;
                data.savedAtUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                File.WriteAllText(TempPath, JsonUtility.ToJson(data, true), Utf8);

                if (!File.Exists(MainPath))
                {
                    File.Move(TempPath, MainPath);
                    return true;
                }

                try
                {
                    File.Replace(TempPath, MainPath, BackupPath, true);
                }
                catch (Exception e) when (e is PlatformNotSupportedException || e is IOException || e is UnauthorizedAccessException)
                {
                    // Alguns sistemas de arquivos não suportam a troca atômica: faz em passos.
                    File.Copy(MainPath, BackupPath, true);
                    File.Copy(TempPath, MainPath, true);
                    File.Delete(TempPath);
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[RetroRunner] Não foi possível salvar em {Folder}: {e.Message}");
                return false;
            }
        }

        /// <summary>Apaga o save e a cópia (o jogo volta ao tutorial).</summary>
        public void Delete()
        {
            foreach (var path in new[] { MainPath, BackupPath, TempPath, CorruptPath })
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        static bool TryRead(string path, out SaveData data)
        {
            data = null;
            if (!File.Exists(path))
                return false;

            try
            {
                string json = File.ReadAllText(path, Utf8);
                if (string.IsNullOrWhiteSpace(json))
                    return false;
                data = JsonUtility.FromJson<SaveData>(json);
                return data != null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[RetroRunner] Não foi possível ler {path}: {e.Message}");
                return false;
            }
        }

        static void TryMove(string from, string to)
        {
            try
            {
                if (File.Exists(to))
                    File.Delete(to);
                File.Move(from, to);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[RetroRunner] Não foi possível mover {from}: {e.Message}");
            }
        }
    }
}
