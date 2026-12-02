using System;
using System.Collections.Generic;

namespace RetroRunner.Localization
{
    /// <summary>
    /// Tabela de textos: primeira linha "key,pt-BR,en,...", depois uma linha por chave.
    /// Linhas vazias e linhas que começam com # são ignoradas.
    /// </summary>
    public sealed class LocTable
    {
        readonly Dictionary<string, string[]> rows = new Dictionary<string, string[]>(StringComparer.Ordinal);
        readonly string[] languages;
        readonly List<string> duplicateKeys = new List<string>();

        public LocTable(string csv)
        {
            var parsed = CsvTable.Parse(csv);
            if (parsed.Count == 0)
            {
                languages = Array.Empty<string>();
                return;
            }

            var header = parsed[0];
            languages = new string[Math.Max(0, header.Length - 1)];
            for (int i = 1; i < header.Length; i++)
                languages[i - 1] = header[i].Trim();

            for (int r = 1; r < parsed.Count; r++)
            {
                var row = parsed[r];
                string key = row[0].Trim();
                if (key.Length == 0 || key[0] == '#')
                    continue;

                var values = new string[languages.Length];
                for (int i = 0; i < values.Length; i++)
                    values[i] = i + 1 < row.Length ? row[i + 1] : "";

                if (rows.ContainsKey(key))
                    duplicateKeys.Add(key);
                rows[key] = values;
            }
        }

        public IReadOnlyList<string> Languages => languages;
        public IEnumerable<string> Keys => rows.Keys;
        public int Count => rows.Count;

        /// <summary>Chaves que aparecem mais de uma vez (a última vence).</summary>
        public IReadOnlyList<string> DuplicateKeys => duplicateKeys;

        public bool HasLanguage(string language) => Array.IndexOf(languages, language) >= 0;

        public bool HasKey(string key) => key != null && rows.ContainsKey(key);

        /// <summary>Texto da chave no idioma. Falso se a chave não existe ou está vazia nesse idioma.</summary>
        public bool TryGet(string key, string language, out string value)
        {
            value = null;
            int index = Array.IndexOf(languages, language);
            if (index < 0 || key == null || !rows.TryGetValue(key, out var values))
                return false;

            value = values[index];
            return !string.IsNullOrEmpty(value);
        }
    }
}
