using System;
using UnityEngine.UIElements;

namespace RetroRunner.UI
{
    /// <summary>Atalhos para montar a interface por código (o visual fica em GameUI.uss).</summary>
    public static class UiFactory
    {
        public static VisualElement Element(VisualElement parent, params string[] classes)
        {
            var element = new VisualElement();
            AddClasses(element, classes);
            parent?.Add(element);
            return element;
        }

        public static Label Label(VisualElement parent, string text, params string[] classes)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            AddClasses(label, classes);
            parent?.Add(label);
            return label;
        }

        /// <summary>
        /// Botão sem o visual padrão do Unity e que não recebe foco do teclado: assim,
        /// digitar com o jogo em foco nunca aperta um botão sem querer.
        /// </summary>
        public static Button Button(VisualElement parent, Action onClick, params string[] classes)
        {
            var button = new Button(onClick) { focusable = false };
            button.RemoveFromClassList(UnityEngine.UIElements.Button.ussClassName);
            button.AddToClassList("btn");
            AddClasses(button, classes);
            parent?.Add(button);
            return button;
        }

        public static void SetVisible(VisualElement element, bool visible)
            => element.EnableInClassList("hidden", !visible);

        public static bool IsVisible(VisualElement element) => !element.ClassListContains("hidden");

        /// <summary>Troca o texto só quando muda (evita refazer o layout a cada quadro).</summary>
        public static void SetText(TextElement element, string text)
        {
            if (element.text != text)
                element.text = text;
        }

        static void AddClasses(VisualElement element, string[] classes)
        {
            foreach (var name in classes)
                element.AddToClassList(name);
        }
    }
}
