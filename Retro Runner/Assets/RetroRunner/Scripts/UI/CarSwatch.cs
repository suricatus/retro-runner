using RetroRunner.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace RetroRunner.UI
{
    /// <summary>
    /// Silhueta lateral do carro, nas proporções do catálogo e na cor escolhida. Ilustra os
    /// cartões do menu e do tutorial até existirem miniaturas dos modelos definitivos.
    /// </summary>
    public sealed class CarSwatch : VisualElement
    {
        static readonly Color Glass = new Color(0.08f, 0.1f, 0.18f);
        static readonly Color Tire = new Color(0.06f, 0.06f, 0.08f);
        static readonly Color Rim = new Color(0.55f, 0.55f, 0.6f);
        static readonly Color Taillight = new Color(1f, 0.15f, 0.2f);
        static readonly Color Trim = new Color(0.12f, 0.12f, 0.15f);

        CarVisual visual;
        Color paint = Color.white;

        public CarSwatch()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Set(CarVisual carVisual, Color carPaint)
        {
            if (visual == carVisual && paint == carPaint)
                return;

            visual = carVisual;
            paint = carPaint;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            if (visual == null)
                return;

            var rect = contentRect;
            if (rect.width < 4 || rect.height < 4)
                return;

            var v = visual;
            float bodyBottom = v.groundClearance;
            float bodyTop = bodyBottom + v.bodyHeight;
            float cabinTop = bodyTop + v.cabinHeight;
            float half = v.length / 2f;

            // Escala para caber no retângulo, com o chão embaixo e a frente para a direita.
            float scale = Mathf.Min(rect.width / (v.length + 0.3f), rect.height / (cabinTop + 0.1f));
            float groundY = rect.center.y + cabinTop * scale / 2f;
            float centerX = rect.center.x;
            Vector2 P(float z, float y) => new Vector2(centerX + z * scale, groundY - y * scale);

            var painter = context.painter2D;

            // Cabine com para-brisa inclinado na frente.
            float c0 = v.cabinOffsetZ - v.cabinLength / 2f;
            float c1 = v.cabinOffsetZ + v.cabinLength / 2f;
            float slant = v.cabinLength * 0.22f;
            Polygon(painter, paint * 0.78f, P(c0, bodyTop), P(c0 + slant * 0.3f, cabinTop), P(c1 - slant, cabinTop), P(c1, bodyTop));
            float inset = 0.08f;
            Polygon(painter, Glass,
                P(c0 + inset + slant * 0.3f, bodyTop + 0.02f), P(c0 + inset + slant * 0.3f, cabinTop - inset),
                P(c1 - slant - inset * 0.4f, cabinTop - inset), P(c1 - inset * 1.5f, bodyTop + 0.02f));

            // Carroceria, com o capô levemente mais baixo na frente.
            Polygon(painter, paint, P(-half, bodyBottom), P(-half, bodyTop), P(half - 0.15f, bodyTop - v.bodyHeight * 0.12f),
                P(half, bodyTop - v.bodyHeight * 0.3f), P(half, bodyBottom));
            Polygon(painter, Taillight, P(-half - 0.02f, bodyTop - 0.22f), P(-half - 0.02f, bodyTop - 0.08f), P(-half + 0.12f, bodyTop - 0.08f), P(-half + 0.12f, bodyTop - 0.22f));

            if (v.spoiler)
            {
                Polygon(painter, Trim, P(-half + 0.1f, bodyTop), P(-half + 0.1f, bodyTop + 0.2f), P(-half + 0.16f, bodyTop + 0.2f), P(-half + 0.16f, bodyTop));
                Polygon(painter, Trim, P(-half - 0.05f, bodyTop + 0.2f), P(-half - 0.05f, bodyTop + 0.27f), P(-half + 0.5f, bodyTop + 0.27f), P(-half + 0.5f, bodyTop + 0.2f));
            }

            float wheelZ = half - v.wheelRadius * 1.55f;
            foreach (float z in new[] { -wheelZ, wheelZ })
            {
                Circle(painter, Tire, P(z, v.wheelRadius), v.wheelRadius * scale);
                Circle(painter, Rim, P(z, v.wheelRadius), v.wheelRadius * scale * 0.45f);
            }
        }

        static void Polygon(Painter2D painter, Color color, params Vector2[] points)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(points[0]);
            for (int i = 1; i < points.Length; i++)
                painter.LineTo(points[i]);
            painter.ClosePath();
            painter.Fill();
        }

        static void Circle(Painter2D painter, Color color, Vector2 center, float radius)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
