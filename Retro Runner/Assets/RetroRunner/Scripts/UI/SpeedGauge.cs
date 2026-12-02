using UnityEngine;
using UnityEngine.UIElements;

namespace RetroRunner.UI
{
    /// <summary>Velocímetro: arco de 270° com abertura embaixo, desenhado com Painter2D.</summary>
    public sealed class SpeedGauge : VisualElement
    {
        // Em UI Toolkit o eixo Y aponta para baixo: 0° = direita, 90° = embaixo.
        // O arco vai de 135° (embaixo à esquerda) a 405° (embaixo à direita) no sentido horário.
        const float StartAngle = 135f;
        const float Sweep = 270f;

        static readonly Color TrackColor = new Color(1f, 1f, 1f, 0.14f);

        float value01;
        Color fillColor = Color.white;

        public SpeedGauge()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("gauge");
            generateVisualContent += Draw;
        }

        public float Thickness { get; set; } = 9f;

        public void SetValue(float value, Color color)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Abs(value - value01) < 0.001f && color == fillColor)
                return;

            value01 = value;
            fillColor = color;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            var rect = contentRect;
            float size = Mathf.Min(rect.width, rect.height);
            if (size <= Thickness * 2)
                return;

            var center = rect.center;
            float radius = size / 2f - Thickness / 2f - 1f;
            var painter = context.painter2D;
            painter.lineWidth = Thickness;
            painter.lineCap = LineCap.Round;

            painter.strokeColor = TrackColor;
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(StartAngle), Angle.Degrees(StartAngle + Sweep));
            painter.Stroke();

            if (value01 <= 0.002f)
                return;

            painter.strokeColor = fillColor;
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(StartAngle), Angle.Degrees(StartAngle + Sweep * value01));
            painter.Stroke();
        }
    }
}
