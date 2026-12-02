using RetroRunner.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace RetroRunner.UI
{
    /// <summary>
    /// Desenho pequeno de um item nos cartões do menu (peça, luz, horário ou cenário), feito
    /// com Painter2D. Desenha num espaço de 100 × 40 unidades, centralizado no elemento.
    /// </summary>
    public sealed class ItemIcon : VisualElement
    {
        static readonly Color Glass = new Color(0.08f, 0.1f, 0.18f);
        static readonly Color Tire = new Color(0.06f, 0.06f, 0.08f);
        static readonly Color Trim = new Color(0.1f, 0.1f, 0.13f);
        static readonly Color Metal = new Color(0.5f, 0.5f, 0.55f);
        static readonly Color Chrome = new Color(0.86f, 0.88f, 0.92f);
        static readonly Color Gold = new Color(0.9f, 0.7f, 0.25f);

        ItemDefinition item;
        TimeOfDayMode? time;
        Color body = new Color(0.55f, 0.55f, 0.6f);

        Painter2D painter;
        Vector2 origin;
        float scale;

        public ItemIcon()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void SetItem(ItemDefinition value)
        {
            item = value;
            time = null;
            MarkDirtyRepaint();
        }

        public void SetTime(TimeOfDayMode value)
        {
            time = value;
            item = null;
            MarkDirtyRepaint();
        }

        /// <summary>Cor da carroceria nos desenhos que mostram o carro.</summary>
        public void SetBodyColor(Color color)
        {
            if (color == body)
                return;
            body = color;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            var rect = contentRect;
            if (rect.width < 4 || rect.height < 4)
                return;

            painter = context.painter2D;
            scale = Mathf.Min(rect.width / 100f, rect.height / 40f);
            origin = rect.center - new Vector2(50f, 20f) * scale;

            if (time.HasValue)
            {
                DrawTime(time.Value);
                return;
            }
            if (item == null)
                return;

            switch (item.Slot)
            {
                case ItemSlot.Underglow: DrawUnderglow(); break;
                case ItemSlot.Taillights: DrawTaillights(); break;
                case ItemSlot.Spoiler: DrawSpoiler(); break;
                case ItemSlot.Headlights: DrawFront(headlights: true); break;
                case ItemSlot.Grille: DrawFront(headlights: false); break;
                case ItemSlot.Wheels: DrawWheel(); break;
                case ItemSlot.Exhaust: DrawExhaust(); break;
                case ItemSlot.Scenery: DrawScenery(); break;
            }
        }

        // ---------- Peças ----------

        void DrawUnderglow()
        {
            if (!item.IsDefault)
            {
                if (item.Hex == null)
                {
                    for (int i = 0; i < 6; i++)
                        Rect(16 + i * 11.3f, 28, 11.3f, 4, Color.HSVToRGB(i / 6f, 0.85f, 1f));
                }
                else
                {
                    var glow = ColorOf(item);
                    Rect(12, 27, 76, 7, WithAlpha(glow, 0.25f));
                    Rect(16, 28, 68, 5, WithAlpha(glow, 0.5f));
                    Rect(22, 29, 56, 3, glow);
                }
            }

            Poly(Shade(body, 0.75f), (34, 13), (40, 6), (62, 6), (68, 13));
            Rect(18, 13, 64, 13, body);
            Circle(30, 27, 5.5f, Tire);
            Circle(70, 27, 5.5f, Tire);
        }

        void DrawTaillights()
        {
            var lamp = ColorOf(item);
            Poly(Glass, (30, 11), (34, 4), (66, 4), (70, 11));
            Rect(20, 11, 60, 19, body);
            Rect(18, 28, 64, 5, Trim);
            Rect(21, 12, 18, 8, WithAlpha(lamp, 0.35f));
            Rect(61, 12, 18, 8, WithAlpha(lamp, 0.35f));
            Rect(23, 13.5f, 14, 5, lamp);
            Rect(63, 13.5f, 14, 5, lamp);
            Circle(28, 34, 4, Tire);
            Circle(72, 34, 4, Tire);
        }

        void DrawSpoiler()
        {
            // Traseira de lado: o carro aponta para a direita.
            Poly(Shade(body, 0.75f), (46, 18), (56, 7), (96, 7), (96, 18));
            Rect(8, 18, 88, 14, body);
            Circle(28, 32, 6.5f, Tire);
            Circle(28, 32, 3f, Metal);

            switch (item.Id)
            {
                case "ducktail":
                    Poly(Shade(body, 0.85f), (8, 18), (5, 13), (22, 16.5f), (22, 18));
                    break;
                case "wing":
                    Rect(14, 12, 2.5f, 6, Trim);
                    Rect(6, 9.5f, 22, 3, Trim);
                    break;
                case "gt":
                    Rect(14, 6, 3, 12, Trim);
                    Rect(3, 3, 28, 3.5f, Trim);
                    Rect(2, 1, 2.5f, 9, Trim);
                    break;
            }
        }

        void DrawFront(bool headlights)
        {
            var headlight = headlights ? item : ItemCatalog.DefaultFor(ItemSlot.Headlights);
            var grille = headlights ? ItemCatalog.DefaultFor(ItemSlot.Grille) : item;
            var lamp = ColorOf(headlight);

            Poly(Glass, (28, 12), (33, 4), (67, 4), (72, 12));
            Rect(18, 12, 64, 19, body);
            Rect(16, 30, 68, 5, Trim);

            switch (headlight.Id)
            {
                case "round":
                    foreach (float x in new[] { 24f, 31.5f, 68.5f, 76f })
                        Circle(x, 17.5f, 3.2f, lamp);
                    break;
                case "led":
                    Rect(20, 14, 60, 2.5f, lamp);
                    break;
                case "xenon":
                    Poly(lamp, (20, 15), (35, 17), (35, 20), (20, 19));
                    Poly(lamp, (80, 15), (65, 17), (65, 20), (80, 19));
                    break;
                case "popup":
                    Rect(21, 8, 15, 4.5f, Shade(body, 0.85f));
                    Rect(64, 8, 15, 4.5f, Shade(body, 0.85f));
                    Rect(22, 9, 13, 2.5f, lamp);
                    Rect(65, 9, 13, 2.5f, lamp);
                    break;
                default:
                    Rect(21, 15, 13, 5, lamp);
                    Rect(66, 15, 13, 5, lamp);
                    break;
            }

            Rect(37, 21, 26, 8, new Color(0.03f, 0.03f, 0.04f));
            switch (grille.Id)
            {
                case "mesh":
                    for (int r = 0; r < 2; r++)
                    {
                        for (int c = 0; c < 6; c++)
                            Rect(38.5f + c * 4.1f + (r == 1 ? 1f : 0f), 22.2f + r * 3.4f, 2.4f, 2.2f, Metal);
                    }
                    break;
                case "chrome":
                    Frame(37, 21, 26, 8, 1.2f, Chrome);
                    Rect(37, 23.6f, 26, 0.9f, Chrome);
                    Rect(37, 26.2f, 26, 0.9f, Chrome);
                    break;
                case "neon":
                    Frame(37, 21, 26, 8, 1.2f, ColorOf(grille));
                    break;
                default:
                    Rect(38, 23.5f, 24, 0.8f, Metal);
                    Rect(38, 26.2f, 24, 0.8f, Metal);
                    break;
            }
        }

        void DrawWheel()
        {
            Circle(50, 20, 17, Tire);
            switch (item.Id)
            {
                case "whitewall":
                    Circle(50, 20, 12.5f, new Color(0.93f, 0.93f, 0.9f));
                    Circle(50, 20, 10f, Tire);
                    Circle(50, 20, 6f, Chrome);
                    break;
                case "chrome":
                    Circle(50, 20, 12f, Chrome);
                    Spokes(Trim);
                    Circle(50, 20, 3f, Trim);
                    break;
                case "gold":
                    Circle(50, 20, 12f, Gold);
                    Spokes(Shade(Gold, 0.55f));
                    Circle(50, 20, 3f, Trim);
                    break;
                case "neon":
                    Circle(50, 20, 13f, ColorOf(item));
                    Circle(50, 20, 10f, Tire);
                    Circle(50, 20, 3.5f, ColorOf(item));
                    break;
                default:
                    Circle(50, 20, 8.5f, Metal);
                    Circle(50, 20, 3f, Trim);
                    break;
            }
        }

        void Spokes(Color color)
        {
            for (int i = 0; i < 5; i++)
            {
                float angle = i * Mathf.PI * 2f / 5f - Mathf.PI / 2f;
                Circle(50 + Mathf.Cos(angle) * 7.5f, 20 + Mathf.Sin(angle) * 7.5f, 2.2f, color);
            }
        }

        void DrawExhaust()
        {
            Rect(10, 4, 80, 22, body);
            Rect(8, 24, 84, 6, Trim);

            float[] xs;
            float radius = 3.2f;
            switch (item.Id)
            {
                case "dual": xs = new[] { 28f, 72f }; break;
                case "center": xs = new[] { 50f }; radius = 5f; break;
                case "quad": xs = new[] { 22f, 31f, 69f, 78f }; radius = 2.8f; break;
                default: xs = new[] { 72f }; break;
            }

            var pipe = item.IsDefault ? Metal : Chrome;
            foreach (float x in xs)
            {
                Circle(x, 33, radius, pipe);
                Circle(x, 33, radius * 0.55f, Tire);
            }
        }

        // ---------- Mundo ----------

        void DrawTime(TimeOfDayMode mode)
        {
            switch (mode)
            {
                case TimeOfDayMode.Day:
                    Sky(new Color(0.25f, 0.52f, 0.92f), new Color(0.75f, 0.88f, 1f), 0, 100);
                    Circle(72, 11, 5, new Color(1f, 0.97f, 0.85f));
                    break;
                case TimeOfDayMode.Dusk:
                    Sky(new Color(0.2f, 0.07f, 0.36f), new Color(1f, 0.45f, 0.36f), 0, 100);
                    Circle(50, 32, 9, new Color(1f, 0.6f, 0.3f));
                    break;
                case TimeOfDayMode.Night:
                    NightSky(0, 100);
                    break;
                default:
                    Sky(new Color(0.25f, 0.52f, 0.92f), new Color(0.75f, 0.88f, 1f), 0, 50);
                    Circle(22, 12, 5, new Color(1f, 0.97f, 0.85f));
                    NightSky(50, 50);
                    break;
            }
            Rect(0, 32, 100, 8, new Color(0.08f, 0.07f, 0.1f));
        }

        void NightSky(float x, float width)
        {
            Sky(new Color(0.02f, 0.02f, 0.07f), new Color(0.12f, 0.08f, 0.28f), x, width);
            Circle(x + width * 0.7f, 11, 4.5f, new Color(0.92f, 0.94f, 1f));
            var star = new Color(1f, 1f, 1f, 0.85f);
            Circle(x + width * 0.15f, 7, 0.8f, star);
            Circle(x + width * 0.35f, 15, 0.7f, star);
            Circle(x + width * 0.45f, 5, 0.9f, star);
            Circle(x + width * 0.9f, 22, 0.7f, star);
        }

        void DrawScenery()
        {
            switch (item.Id)
            {
                case "forest":
                    Sky(new Color(0.3f, 0.55f, 0.85f), new Color(0.8f, 0.9f, 0.95f), 0, 100);
                    Poly(new Color(0.35f, 0.45f, 0.5f), (0, 30), (18, 12), (34, 26), (52, 8), (72, 24), (88, 14), (100, 22), (100, 30));
                    Rect(0, 30, 100, 10, new Color(0.17f, 0.3f, 0.12f));
                    foreach (float x in new[] { 12f, 26f, 76f, 90f })
                        Poly(new Color(0.08f, 0.24f, 0.12f), (x - 6, 34), (x, 16), (x + 6, 34));
                    break;
                case "coast":
                    Sky(new Color(0.3f, 0.6f, 0.95f), new Color(0.85f, 0.93f, 1f), 0, 100);
                    Rect(0, 26, 100, 14, new Color(0.08f, 0.38f, 0.55f));
                    Poly(new Color(0.88f, 0.78f, 0.56f), (0, 40), (0, 27), (40, 30), (55, 40));
                    Rect(18, 14, 2.5f, 16, new Color(0.45f, 0.32f, 0.2f));
                    Poly(new Color(0.18f, 0.5f, 0.2f), (8, 18), (19, 12), (30, 18), (19, 15));
                    break;
                case "desert":
                    Sky(new Color(0.35f, 0.55f, 0.85f), new Color(1f, 0.85f, 0.65f), 0, 100);
                    Rect(58, 14, 30, 16, new Color(0.68f, 0.36f, 0.22f));
                    Rect(0, 30, 100, 10, new Color(0.86f, 0.64f, 0.42f));
                    var cactus = new Color(0.25f, 0.45f, 0.2f);
                    Rect(24, 14, 4, 20, cactus);
                    Rect(18, 18, 2.5f, 7, cactus);
                    Rect(18, 23, 7, 2.5f, cactus);
                    Rect(31, 16, 2.5f, 7, cactus);
                    Rect(27, 21, 6, 2.5f, cactus);
                    break;
                case "neon":
                    Sky(new Color(0.06f, 0.02f, 0.14f), new Color(0.55f, 0.12f, 0.45f), 0, 100);
                    Circle(50, 26, 11, new Color(1f, 0.55f, 0.35f));
                    Rect(36, 22, 28, 1.2f, new Color(0.3f, 0.06f, 0.3f));
                    Rect(36, 25.5f, 28, 1.6f, new Color(0.3f, 0.06f, 0.3f));
                    Rect(0, 28, 100, 12, new Color(0.04f, 0.02f, 0.07f));
                    var line = new Color(0.85f, 0.3f, 1f);
                    Rect(0, 28, 100, 0.8f, line);
                    Rect(0, 32, 100, 0.6f, line);
                    Rect(0, 37, 100, 0.6f, line);
                    foreach (float x in new[] { 10f, 30f, 50f, 70f, 90f })
                        Poly(line, (x - 0.4f, 28), (x + 0.4f, 28), (x + (x - 50) * 0.3f + 0.5f, 40), (x + (x - 50) * 0.3f - 0.5f, 40));
                    break;
                default:
                    Sky(new Color(0.2f, 0.07f, 0.36f), new Color(1f, 0.45f, 0.36f), 0, 100);
                    var building = new Color(0.16f, 0.12f, 0.25f);
                    Rect(4, 12, 14, 24, building);
                    Rect(20, 18, 12, 18, building);
                    Rect(66, 8, 14, 28, building);
                    Rect(82, 16, 14, 20, building);
                    var window = new Color(0.1f, 0.9f, 1f);
                    Rect(6, 18, 10, 1.5f, window);
                    Rect(68, 14, 10, 1.5f, new Color(1f, 0.3f, 0.75f));
                    Rect(68, 22, 10, 1.5f, new Color(1f, 0.3f, 0.75f));
                    Rect(0, 34, 100, 6, new Color(0.08f, 0.07f, 0.1f));
                    break;
            }
        }

        void Sky(Color top, Color horizon, float x, float width)
        {
            const int bands = 8;
            for (int i = 0; i < bands; i++)
                Rect(x, i * 40f / bands, width, 40f / bands + 0.3f, Color.Lerp(top, horizon, i / (bands - 1f)));
        }

        // ---------- Formas ----------

        Vector2 P(float x, float y) => origin + new Vector2(x, y) * scale;

        void Rect(float x, float y, float width, float height, Color color)
            => Poly(color, (x, y), (x + width, y), (x + width, y + height), (x, y + height));

        void Frame(float x, float y, float width, float height, float thickness, Color color)
        {
            Rect(x, y, width, thickness, color);
            Rect(x, y + height - thickness, width, thickness, color);
            Rect(x, y, thickness, height, color);
            Rect(x + width - thickness, y, thickness, height, color);
        }

        void Poly(Color color, params (float x, float y)[] points)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(P(points[0].x, points[0].y));
            for (int i = 1; i < points.Length; i++)
                painter.LineTo(P(points[i].x, points[i].y));
            painter.ClosePath();
            painter.Fill();
        }

        void Circle(float x, float y, float radius, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(P(x, y), radius * scale, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.ClosePath();
            painter.Fill();
        }

        static Color ColorOf(ItemDefinition definition)
            => definition != null && definition.Hex != null && ColorUtility.TryParseHtmlString(definition.Hex, out var color) ? color : Color.white;

        static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        static Color Shade(Color color, float factor) => new Color(color.r * factor, color.g * factor, color.b * factor, color.a);
    }
}
