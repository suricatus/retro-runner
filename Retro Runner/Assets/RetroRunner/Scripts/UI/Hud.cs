using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace RetroRunner.UI
{
    /// <summary>
    /// HUD provisório: velocímetro no canto superior direito com os pontos logo abaixo
    /// (como no rascunho), barra de turbo e um painel de depuração opcional.
    /// Criado por código; na fase de menus vira UI definitiva.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        public struct Data
        {
            public double speedKmh;
            public double maxSpeedKmh;
            public double points;
            public double boostCharge01;
            public bool boosting;
            public double boostTimeLeft01;
            public bool globalCapture;
            public string debugText;
        }

        static readonly CultureInfo PtBr = SafeCulture("pt-BR");

        static readonly Color SlowColor = new Color(0.2f, 0.9f, 1f);
        static readonly Color FastColor = new Color(1f, 0.25f, 0.7f);
        static readonly Color BoostColor = new Color(1f, 0.6f, 0.15f);

        Font font;
        Image speedFill;
        Text speedText;
        Text pointsText;
        Image boostFill;
        Text boostLabel;
        Text warningText;
        Text debugText;
        GameObject debugPanel;

        public bool DebugVisible
        {
            get => debugPanel != null && debugPanel.activeSelf;
            set { if (debugPanel != null) debugPanel.SetActive(value); }
        }

        public void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640, 360);
            scaler.matchWidthOrHeight = 0.5f;

            var ring = CreateRingSprite(128, 0.8f);

            // Velocímetro: arco de 270° com abertura embaixo.
            var gauge = Rect("Speedometer", transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -14), new Vector2(118, 118));
            ArcImage("Track", gauge, ring, new Color(1, 1, 1, 0.14f)).fillAmount = 0.75f;
            speedFill = ArcImage("Fill", gauge, ring, SlowColor);
            speedText = Label("Speed", gauge, "0", 36, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(speedText.rectTransform, new Vector2(0, 6));
            var unit = Label("Unit", gauge, "km/h", 11, TextAnchor.MiddleCenter, FontStyle.Normal);
            Stretch(unit.rectTransform, new Vector2(0, -22));

            pointsText = Label("Points", transform, "0 pts", 17, TextAnchor.UpperCenter, FontStyle.Bold);
            Place(pointsText.rectTransform, new Vector2(1, 1), new Vector2(-14, -136), new Vector2(118, 24));

            var boostTrack = Rect("BoostBar", transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -162), new Vector2(98, 6));
            var trackImage = boostTrack.gameObject.AddComponent<Image>();
            trackImage.color = new Color(1, 1, 1, 0.14f);
            boostFill = Rect("Fill", boostTrack, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            boostFill.sprite = WhiteSprite();
            boostFill.type = Image.Type.Filled;
            boostFill.fillMethod = Image.FillMethod.Horizontal;
            boostFill.color = BoostColor;
            boostLabel = Label("BoostLabel", transform, "TURBO!", 13, TextAnchor.UpperCenter, FontStyle.Bold);
            Place(boostLabel.rectTransform, new Vector2(1, 1), new Vector2(-14, -170), new Vector2(118, 20));
            boostLabel.color = BoostColor;

            warningText = Label("Warning", transform, "Captura global indisponível: contando só as teclas digitadas com o jogo em foco.", 11, TextAnchor.LowerCenter, FontStyle.Normal);
            Place(warningText.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(560, 20));
            warningText.color = new Color(1f, 0.8f, 0.4f);

            debugPanel = Rect("Debug", transform, Vector2.zero, Vector2.zero, new Vector2(10, 10), new Vector2(300, 90)).gameObject;
            debugPanel.GetComponent<RectTransform>().pivot = Vector2.zero;
            debugText = Label("DebugText", debugPanel.transform, "", 11, TextAnchor.LowerLeft, FontStyle.Normal);
            Stretch(debugText.rectTransform, Vector2.zero);
            debugText.color = new Color(1, 1, 1, 0.85f);
        }

        public void Show(in Data data)
        {
            double max = data.maxSpeedKmh > 0 ? data.maxSpeedKmh : 1;
            float speed01 = Mathf.Clamp01((float)(data.speedKmh / max));
            speedFill.fillAmount = 0.75f * speed01;
            speedFill.color = data.boosting ? BoostColor : Color.Lerp(SlowColor, FastColor, speed01);
            speedText.text = Mathf.RoundToInt((float)data.speedKmh).ToString(CultureInfo.InvariantCulture);

            pointsText.text = $"{System.Math.Floor(data.points).ToString("N0", PtBr)} pts";

            boostFill.fillAmount = data.boosting ? (float)data.boostTimeLeft01 : (float)data.boostCharge01;
            boostLabel.enabled = data.boosting && Mathf.Repeat(Time.unscaledTime, 0.5f) < 0.35f;

            warningText.enabled = !data.globalCapture;

            if (DebugVisible)
                debugText.text = data.debugText;
        }

        Image ArcImage(string name, RectTransform parent, Sprite sprite, Color color)
        {
            var rect = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            // Radial360 começa embaixo (6h); girando -45° o arco começa em ~7h30 e termina em ~4h30.
            rect.localRotation = Quaternion.Euler(0, 0, -45f);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial360;
            image.fillOrigin = (int)Image.Origin360.Bottom;
            image.fillClockwise = true;
            image.raycastTarget = false;
            return image;
        }

        Text Label(string name, Transform parent, string text, int size, TextAnchor anchor, FontStyle style)
        {
            var rect = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = anchor;
            label.color = Color.white;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.6f);
            shadow.effectDistance = new Vector2(1, -1);
            return label;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = anchorMax == anchorMin ? anchorMin : new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Stretch(RectTransform rect, Vector2 offset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = Vector2.zero;
        }

        /// <summary>Anel branco com borda suavizada, gerado em tempo de execução.</summary>
        static Sprite CreateRingSprite(int size, float innerRadius01)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "HudRing", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            float center = (size - 1) / 2f;
            float outer = size / 2f - 1f;
            float inner = outer * innerRadius01;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                    float alpha = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite WhiteSprite()
        {
            var texture = Texture2D.whiteTexture;
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        }

        static CultureInfo SafeCulture(string name)
        {
            try
            {
                return CultureInfo.GetCultureInfo(name);
            }
            catch (CultureNotFoundException)
            {
                return CultureInfo.InvariantCulture;
            }
        }
    }
}
