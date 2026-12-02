#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroRunner.Typing
{
    /// <summary>
    /// Conta teclas pressionadas em qualquer programa do Windows, usando um hook de teclado
    /// de baixo nível (WH_KEYBOARD_LL) numa thread própria.
    ///
    /// Privacidade: o callback só incrementa um contador. O código da tecla é usado apenas
    /// para ignorar tecla segurada e modificadores (Shift, Ctrl, Alt, Win); nada é guardado
    /// nem enviado.
    ///
    /// Robustez: se o callback demorar demais uma vez (ex.: pausa longa do coletor de lixo),
    /// o Windows remove o hook em silêncio, sem avisar. Por isso a thread do hook o renova
    /// periodicamente (instala um novo antes de soltar o antigo, sem perder teclas).
    ///
    /// Limitações conhecidas:
    /// - Teclas digitadas em programas rodando como administrador não chegam ao hook (UIPI).
    /// - Telas seguras do Windows (UAC, Ctrl+Alt+Del) também não.
    /// </summary>
    public sealed class WindowsGlobalKeystrokeSource : IKeystrokeSource
    {
        /// <summary>De quanto em quanto tempo o hook é renovado. Lido ao iniciar.</summary>
        public static uint HookRenewIntervalMs { get; set; } = 60_000;

        /// <summary>Quantas vezes o hook foi renovado desde o início (diagnóstico).</summary>
        public static int HookRenewals => Hook.Renewals;

        public bool IsGlobal => true;

        /// <summary>
        /// Teclas "injetadas" por software (macros, autoclickers, SendInput). Ignoradas por
        /// padrão para dificultar trapaça.
        /// </summary>
        public bool CountInjectedKeys
        {
            get => Hook.CountInjected;
            set => Hook.CountInjected = value;
        }

        public bool Start() => Hook.Start();

        public int ConsumeKeystrokes() => Hook.Consume();

        public void Dispose() => Hook.Stop();

        /// <summary>
        /// Estado estático: o callback nativo precisa ser um método estático para funcionar
        /// com IL2CPP. Só existe um hook por processo.
        /// </summary>
        static class Hook
        {
            const int WH_KEYBOARD_LL = 13;
            const int WM_KEYDOWN = 0x0100;
            const int WM_KEYUP = 0x0101;
            const int WM_SYSKEYDOWN = 0x0104;
            const int WM_SYSKEYUP = 0x0105;
            const uint WM_QUIT = 0x0012;
            const uint WM_TIMER = 0x0113;
            const uint LLKHF_INJECTED = 0x10;

            delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

            // Referência estática para o GC nunca coletar o delegate enquanto o Windows o usa.
            static readonly LowLevelKeyboardProc Callback = OnKeyboardEvent;
            static readonly object Gate = new object();

            // Só é lido/escrito na thread do hook.
            static readonly bool[] KeyIsDown = new bool[256];

            static Thread thread;
            static volatile uint threadId;
            static volatile bool installed;
            static volatile bool countInjected;
            static bool domainUnloadRegistered;
            static int pending;
            static int renewals;

            public static bool CountInjected
            {
                get => countInjected;
                set => countInjected = value;
            }

            public static int Renewals => Volatile.Read(ref renewals);

            public static bool Start()
            {
                lock (Gate)
                {
                    if (thread != null)
                        return installed;

                    if (!domainUnloadRegistered)
                    {
                        // No Editor, recompilar scripts descarrega o domínio: solta o hook antes.
                        AppDomain.CurrentDomain.DomainUnload += (_, __) => Stop();
                        domainUnloadRegistered = true;
                    }

                    var ready = new ManualResetEventSlim(false);
                    thread = new Thread(() => Run(ready))
                    {
                        IsBackground = true,
                        Name = "RetroRunner.KeyboardHook",
                    };
                    thread.Start();

                    // Se a thread não responder a tempo, ela continua registrada para o Stop() limpá-la.
                    if (!ready.Wait(2000))
                        return false;

                    if (!installed)
                    {
                        // SetWindowsHookEx falhou e a thread já terminou sozinha.
                        thread = null;
                        return false;
                    }

                    return true;
                }
            }

            public static void Stop()
            {
                lock (Gate)
                {
                    if (thread == null)
                        return;

                    if (installed)
                        PostThreadMessage(threadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);

                    thread.Join(1000);
                    thread = null;
                    Array.Clear(KeyIsDown, 0, KeyIsDown.Length);
                    Interlocked.Exchange(ref pending, 0);
                }
            }

            public static int Consume() => Interlocked.Exchange(ref pending, 0);

            static void Run(ManualResetEventSlim ready)
            {
                threadId = GetCurrentThreadId();
                IntPtr hook = Install();
                installed = hook != IntPtr.Zero;
                ready.Set();

                if (!installed)
                    return;

                // Timer da própria thread: chega como WM_TIMER no GetMessage abaixo.
                UIntPtr timer = SetTimer(IntPtr.Zero, UIntPtr.Zero, Math.Max(100u, HookRenewIntervalMs), IntPtr.Zero);

                try
                {
                    // O Windows chama o callback de dentro do GetMessage desta thread.
                    while (GetMessage(out Msg msg, IntPtr.Zero, 0, 0) > 0)
                    {
                        if (msg.message == WM_TIMER && msg.hwnd == IntPtr.Zero)
                            hook = Renew(hook);
                    }
                }
                finally
                {
                    if (timer != UIntPtr.Zero)
                        KillTimer(IntPtr.Zero, timer);
                    UnhookWindowsHookEx(hook);
                    installed = false;
                }
            }

            static IntPtr Install() => SetWindowsHookEx(WH_KEYBOARD_LL, Callback, GetModuleHandle(null), 0);

            /// <summary>
            /// Instala um hook novo e só depois solta o antigo. Se o antigo já tinha sido removido
            /// pelo Windows, o novo volta a contar. Uma tecla que passe pelos dois no instante da
            /// troca é contada uma vez só, porque o estado das teclas é compartilhado.
            /// </summary>
            static IntPtr Renew(IntPtr current)
            {
                IntPtr fresh = Install();
                if (fresh == IntPtr.Zero)
                    return current;

                UnhookWindowsHookEx(current);
                Interlocked.Increment(ref renewals);
                return fresh;
            }

            // Precisa ser rápido: se demorar demais, o Windows remove o hook sem avisar.
            [AOT.MonoPInvokeCallback(typeof(LowLevelKeyboardProc))]
            static IntPtr OnKeyboardEvent(int nCode, IntPtr wParam, IntPtr lParam)
            {
                if (nCode >= 0)
                {
                    int message = wParam.ToInt32();
                    int vk = Marshal.ReadInt32(lParam);              // KBDLLHOOKSTRUCT.vkCode
                    uint flags = (uint)Marshal.ReadInt32(lParam, 8); // KBDLLHOOKSTRUCT.flags

                    if (vk >= 0 && vk < KeyIsDown.Length)
                    {
                        if (message == WM_KEYDOWN || message == WM_SYSKEYDOWN)
                        {
                            // Tecla segurada gera vários KEYDOWN seguidos: só conta o primeiro.
                            if (!KeyIsDown[vk])
                            {
                                KeyIsDown[vk] = true;
                                bool injected = (flags & LLKHF_INJECTED) != 0;
                                if (!IsModifier(vk) && (!injected || countInjected))
                                    Interlocked.Increment(ref pending);
                            }
                        }
                        else if (message == WM_KEYUP || message == WM_SYSKEYUP)
                        {
                            KeyIsDown[vk] = false;
                        }
                    }
                }

                return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
            }

            static bool IsModifier(int vk)
            {
                switch (vk)
                {
                    case 0x10: // VK_SHIFT
                    case 0x11: // VK_CONTROL
                    case 0x12: // VK_MENU (Alt)
                    case 0x5B: // VK_LWIN
                    case 0x5C: // VK_RWIN
                    case 0xA0: // VK_LSHIFT
                    case 0xA1: // VK_RSHIFT
                    case 0xA2: // VK_LCONTROL
                    case 0xA3: // VK_RCONTROL
                    case 0xA4: // VK_LMENU
                    case 0xA5: // VK_RMENU
                        return true;
                    default:
                        return false;
                }
            }

            [DllImport("user32.dll", SetLastError = true)]
            static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

            [DllImport("user32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            static extern bool UnhookWindowsHookEx(IntPtr hhk);

            [DllImport("user32.dll")]
            static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

            [DllImport("user32.dll")]
            static extern int GetMessage(out Msg lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

            [DllImport("user32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            static extern bool PostThreadMessage(uint idThread, uint msg, IntPtr wParam, IntPtr lParam);

            [DllImport("user32.dll")]
            static extern UIntPtr SetTimer(IntPtr hWnd, UIntPtr nIDEvent, uint uElapse, IntPtr lpTimerFunc);

            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            static extern bool KillTimer(IntPtr hWnd, UIntPtr uIDEvent);

            [DllImport("kernel32.dll")]
            static extern uint GetCurrentThreadId();

            [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
            static extern IntPtr GetModuleHandle(string lpModuleName);

            [StructLayout(LayoutKind.Sequential)]
            struct Msg
            {
                public IntPtr hwnd;
                public uint message;
                public IntPtr wParam;
                public IntPtr lParam;
                public uint time;
                public int ptX;
                public int ptY;
            }
        }
    }
}
#endif
