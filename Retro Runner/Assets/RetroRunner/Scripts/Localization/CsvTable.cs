using System.Collections.Generic;
using System.Text;

namespace RetroRunner.Localization
{
    /// <summary>
    /// Leitor de CSV simples: vírgula como separador, campos entre aspas podem ter vírgula,
    /// quebra de linha e aspas duplicadas (""). Aceita BOM e quebras CRLF.
    /// </summary>
    public static class CsvTable
    {
        public static List<string[]> Parse(string text)
        {
            var rows = new List<string[]>();
            if (string.IsNullOrEmpty(text))
                return rows;

            var row = new List<string>();
            var field = new StringBuilder();
            bool quoted = false;
            bool rowHasContent = false;
            int start = text[0] == '﻿' ? 1 : 0;

            for (int i = start; i < text.Length; i++)
            {
                char c = text[i];

                if (quoted)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            field.Append('"');
                            i++;
                        }
                        else
                        {
                            quoted = false;
                        }
                    }
                    else
                    {
                        field.Append(c);
                    }
                    continue;
                }

                switch (c)
                {
                    case '"':
                        quoted = true;
                        rowHasContent = true;
                        break;
                    case ',':
                        row.Add(field.ToString());
                        field.Clear();
                        rowHasContent = true;
                        break;
                    case '\r':
                        break;
                    case '\n':
                        EndRow(rows, row, field, ref rowHasContent);
                        break;
                    default:
                        field.Append(c);
                        rowHasContent = true;
                        break;
                }
            }

            EndRow(rows, row, field, ref rowHasContent);
            return rows;
        }

        static void EndRow(List<string[]> rows, List<string> row, StringBuilder field, ref bool rowHasContent)
        {
            if (rowHasContent)
            {
                row.Add(field.ToString());
                rows.Add(row.ToArray());
            }
            row.Clear();
            field.Clear();
            rowHasContent = false;
        }
    }
}
