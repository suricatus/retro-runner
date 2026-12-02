using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace RetroRunner.Localization
{
    /// <summary>
    /// Textos do jogo no idioma atual. A tabela fica em Resources/Localization/strings.csv
    /// (uma coluna por idioma); para traduzir para outro idioma, basta acrescentar uma coluna.
    ///
    /// Chave sem texto no idioma atual cai para o português; chave inexistente aparece como
    /// "#chave", para ser fácil de achar na tela.
    /// </summary>
    public static class Loc
    {
        public const string Portuguese = "pt-BR";
        public const string English = "en";
        public const string ResourcePath = "Localization/strings";

        /// <summary>Separador de milhar de cada idioma ("." em pt-BR, "," em inglês).</summary>
        public const string GroupSeparatorKey = "format.group";

        static LocTable table;

        /// <summary>Idioma em uso (sempre um dos da tabela).</summary>
        public static string Current { get; private set; } = Portuguese;

        /// <summary>O que foi pedido: um idioma ou vazio (= sistema).</summary>
        public static string Preference { get; private set; } = "";

        public static event Action LanguageChanged;

        public static LocTable Table
        {
            get
            {
                EnsureLoaded();
                return table;
            }
        }

        public static IReadOnlyList<string> Languages => Table.Languages;

        public static void EnsureLoaded()
        {
            if (table != null)
                return;

            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null)
                Debug.LogError($"[RetroRunner] Tabela de textos não encontrada em Resources/{ResourcePath}.csv");
            table = new LocTable(asset != null ? asset.text : "key," + Portuguese);
            if (asset != null)
                Resources.UnloadAsset(asset);
        }

        /// <summary>Troca a tabela (testes).</summary>
        public static void Use(LocTable newTable, string preference = "")
        {
            table = newTable ?? throw new ArgumentNullException(nameof(newTable));
            Current = null;
            SetLanguage(preference);
        }

        /// <param name="preference">Código do idioma, ou vazio para seguir o idioma do sistema.</param>
        public static void SetLanguage(string preference)
        {
            Preference = preference ?? "";
            string resolved = Resolve(Preference, Application.systemLanguage, Table);
            if (resolved == Current)
                return;

            Current = resolved;
            LanguageChanged?.Invoke();
        }

        /// <summary>Próximo idioma da tabela, para um botão que alterna entre eles.</summary>
        public static string NextLanguage()
        {
            var languages = Languages;
            if (languages.Count == 0)
                return Portuguese;
            int index = -1;
            for (int i = 0; i < languages.Count; i++)
            {
                if (languages[i] == Current)
                    index = i;
            }
            return languages[(index + 1) % languages.Count];
        }

        /// <summary>Idioma a usar: o pedido, se existir; senão português em sistemas em português e inglês nos demais.</summary>
        public static string Resolve(string preference, SystemLanguage system, LocTable source)
        {
            if (!string.IsNullOrEmpty(preference) && source.HasLanguage(preference))
                return preference;

            string fromSystem = system == SystemLanguage.Portuguese ? Portuguese : English;
            if (source.HasLanguage(fromSystem))
                return fromSystem;
            return source.Languages.Count > 0 ? source.Languages[0] : Portuguese;
        }

        public static string Get(string key)
        {
            var source = Table;
            if (source.TryGet(key, Current, out var value) || source.TryGet(key, Portuguese, out value))
                return value;
            return "#" + key;
        }

        /// <summary>Texto com valores no lugar de {0}, {1}...</summary>
        public static string Format(string key, params object[] args)
        {
            string pattern = Get(key);
            try
            {
                return string.Format(CultureInfo.InvariantCulture, pattern, args);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }

        /// <summary>Número inteiro com separador de milhar do idioma (12.345 ou 12,345). Arredonda para baixo.</summary>
        public static string Number(double value) => FormatNumber(value, Get(GroupSeparatorKey));

        public static string FormatNumber(double value, string groupSeparator)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                value = 0;

            long number = (long)Math.Floor(value);
            string digits = Math.Abs(number).ToString(CultureInfo.InvariantCulture);
            if (string.IsNullOrEmpty(groupSeparator) || groupSeparator[0] == '#' || digits.Length <= 3)
                return number < 0 ? "-" + digits : digits;

            var builder = new System.Text.StringBuilder(digits.Length + digits.Length / 3 + 1);
            if (number < 0)
                builder.Append('-');
            int firstGroup = digits.Length % 3;
            if (firstGroup == 0)
                firstGroup = 3;
            builder.Append(digits, 0, firstGroup);
            for (int i = firstGroup; i < digits.Length; i += 3)
                builder.Append(groupSeparator).Append(digits, i, 3);
            return builder.ToString();
        }
    }
}
