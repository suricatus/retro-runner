using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Utilities;

namespace RetroRunner.Typing
{
    /// <summary>
    /// Alternativa quando a captura global não está disponível (outro sistema operacional ou
    /// falha ao instalar o hook): conta teclas só enquanto a janela do jogo está em foco.
    /// </summary>
    public sealed class FocusedKeystrokeSource : IKeystrokeSource
    {
        IDisposable subscription;
        int pending;

        public bool IsGlobal => false;

        public bool Start()
        {
            if (subscription != null)
                return true;

            // onAnyButtonPress dispara na transição para "pressionado": tecla segurada conta uma vez.
            subscription = InputSystem.onAnyButtonPress.Call(OnButtonPress);
            return true;
        }

        public int ConsumeKeystrokes()
        {
            int count = pending;
            pending = 0;
            return count;
        }

        public void Dispose()
        {
            subscription?.Dispose();
            subscription = null;
        }

        void OnButtonPress(InputControl control)
        {
            if (control is KeyControl key && !IsModifier(key.keyCode))
                pending++;
        }

        static bool IsModifier(Key key)
        {
            switch (key)
            {
                case Key.LeftShift:
                case Key.RightShift:
                case Key.LeftCtrl:
                case Key.RightCtrl:
                case Key.LeftAlt:
                case Key.RightAlt:
                case Key.LeftMeta:
                case Key.RightMeta:
                    return true;
                default:
                    return false;
            }
        }
    }
}
