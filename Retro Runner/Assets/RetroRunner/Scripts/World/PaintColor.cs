using System.Collections.Generic;
using RetroRunner.Progression;
using UnityEngine;

namespace RetroRunner.World
{
    /// <summary>Converte a cor do catálogo (#RRGGBB) para Color, com cache.</summary>
    public static class PaintColor
    {
        static readonly Dictionary<string, Color> cache = new Dictionary<string, Color>();

        public static Color Of(PaintDefinition paint)
        {
            if (paint == null)
                return Color.white;

            if (!cache.TryGetValue(paint.Hex, out var color))
            {
                if (!ColorUtility.TryParseHtmlString(paint.Hex, out color))
                    color = Color.magenta;
                cache[paint.Hex] = color;
            }
            return color;
        }
    }
}
