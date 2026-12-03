using System;
using System.Runtime.InteropServices;

namespace RetroRunner.Game
{
    /// <summary>
    /// A janela do jogo no Windows: tamanho, borda, "sempre no topo", posição no canto
    /// inferior direito (acima da barra de tarefas) e arrastar pela tela do jogo.
    ///
    /// Só age no jogo compilado para Windows. No Editor (e em outros sistemas) nada acontece,
    /// para não mexer na janela do próprio Editor.
    /// </summary>
    public static class DesktopWindow
    {
        /// <summary>Tamanho da janela em 100%, em pixels lógicos (multiplicado pela escala do Windows).</summary>
        public const int BaseWidth = 640;
        public const int BaseHeight = 400;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        public static bool IsSupported => true;
#else
        public static bool IsSupported => false;
#endif

        /// <summary>Está arrastando a janela agora.</summary>
        public static bool IsDragging { get; private set; }

        /// <summary>O que o último <see cref="Apply"/> fez (vai para o log do jogo).</summary>
        public static string LastResult { get; private set; } = "";

        /// <summary>
        /// Aplica tamanho, borda e "sempre no topo" e posiciona a janela.
        /// </summary>
        /// <param name="scalePercent">Tamanho em % de 640x400 (na escala do Windows).</param>
        /// <param name="toPrimaryCorner">
        /// true = canto inferior direito do monitor principal (ao abrir o jogo); false = mantém
        /// o canto inferior direito onde a janela está (ao mudar uma opção).
        /// </param>
        /// <returns>false fora do Windows, no Editor ou se a janela não foi encontrada.</returns>
        public static bool Apply(int scalePercent, bool borderless, bool alwaysOnTop, bool toPrimaryCorner)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            IntPtr hwnd = Window;
            if (hwnd == IntPtr.Zero)
                return Fail("janela do jogo não encontrada");

            if (IsZoomed(hwnd))
                ShowWindow(hwnd, SwRestore);

            if (originalStyle == 0)
                originalStyle = GetStyle(hwnd, GwlStyle);
            long style = borderless ? originalStyle & ~(WsCaption | WsThickFrame | WsMaximizeBox) : originalStyle;
            long exStyle = GetStyle(hwnd, GwlExStyle);

            // Área de trabalho (sem a barra de tarefas) do monitor onde a janela vai ficar.
            IntPtr monitor = toPrimaryCorner
                ? MonitorFromPoint(new Point(), MonitorDefaultToPrimary)
                : MonitorFromWindow(hwnd, MonitorDefaultToNearest);
            var info = new MonitorInfo { size = Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfo(monitor, ref info))
                return Fail("monitor não encontrado (erro " + Marshal.GetLastWin32Error() + ")");
            Rect work = info.work;

            // Canto inferior direito visível que a janela deve ocupar.
            int anchorRight = work.right, anchorBottom = work.bottom;
            if (!toPrimaryCorner)
            {
                var current = VisibleFrame(hwnd);
                anchorRight = Math.Min(current.right, work.right);
                anchorBottom = Math.Min(current.bottom, work.bottom);
            }

            // Tamanho da área do jogo, e da janela com a borda. Se não couber, diminui mantendo a proporção.
            uint dpi = Dpi(hwnd);
            double factor = scalePercent / 100.0 * dpi / 96.0;
            int clientWidth = (int)Math.Round(BaseWidth * factor);
            int clientHeight = (int)Math.Round(BaseHeight * factor);
            var outer = OuterSize(clientWidth, clientHeight, style, exStyle, dpi);
            int frameWidth = outer.right - outer.left - clientWidth;
            int frameHeight = outer.bottom - outer.top - clientHeight;
            int workWidth = work.right - work.left, workHeight = work.bottom - work.top;
            if (clientWidth + frameWidth > workWidth || clientHeight + frameHeight > workHeight)
            {
                double fit = Math.Min((workWidth - frameWidth) / (double)clientWidth, (workHeight - frameHeight) / (double)clientHeight);
                clientWidth = (int)Math.Floor(clientWidth * fit);
                clientHeight = (int)Math.Floor(clientHeight * fit);
            }
            int width = clientWidth + frameWidth, height = clientHeight + frameHeight;

            // 1) Borda e tamanho.
            SetStyle(hwnd, GwlStyle, style);
            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, width, height, SwpNoMove | SwpNoZOrder | SwpNoActivate | SwpFrameChanged);

            // 2) Posição: no Windows 10/11 a janela com borda tem margens invisíveis (para
            // redimensionar). Alinha a borda visível ao canto, para não sobrar um vão.
            GetWindowRect(hwnd, out var rect);
            var frame = VisibleFrame(hwnd);
            int invisibleLeft = Math.Max(0, frame.left - rect.left);
            int invisibleTop = Math.Max(0, frame.top - rect.top);
            int invisibleRight = Math.Max(0, rect.right - frame.right);
            int invisibleBottom = Math.Max(0, rect.bottom - frame.bottom);
            int x = anchorRight + invisibleRight - (rect.right - rect.left);
            int y = anchorBottom + invisibleBottom - (rect.bottom - rect.top);
            x = Math.Max(x, work.left - invisibleLeft);
            y = Math.Max(y, work.top - invisibleTop);

            // 3) Posição e "sempre no topo" de uma vez.
            if (!SetWindowPos(hwnd, alwaysOnTop ? HwndTopmost : HwndNoTopmost, x, y, 0, 0, SwpNoSize | SwpNoActivate))
                return Fail("SetWindowPos falhou (erro " + Marshal.GetLastWin32Error() + ")");

            LastResult = $"{clientWidth}x{clientHeight} em {x},{y} (área de trabalho {work.left},{work.top} a {work.right},{work.bottom}, " +
                         $"dpi {dpi}, sem borda {borderless}, no topo {alwaysOnTop})";
            return true;
#else
            LastResult = "só no jogo compilado para Windows";
            return false;
#endif
        }

        static bool Fail(string reason)
        {
            LastResult = reason;
            return false;
        }

        /// <summary>Começa a arrastar a janela com o botão do mouse que acabou de ser apertado.</summary>
        public static bool BeginDrag()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            IntPtr hwnd = Window;
            if (hwnd == IntPtr.Zero || IsZoomed(hwnd) || !GetCursorPos(out dragStartCursor) || !GetWindowRect(hwnd, out var rect))
                return false;

            dragStartWindow = new Point { x = rect.left, y = rect.top };
            IsDragging = true;
            return true;
#else
            return false;
#endif
        }

        /// <summary>
        /// Chame a cada quadro: move a janela junto com o mouse até o botão ser solto. Lê o
        /// botão direto do Windows, porque com a janela se movendo o Unity pode perder a soltura.
        /// </summary>
        public static void UpdateDrag()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (!IsDragging)
                return;

            int button = GetSystemMetrics(SmSwapButton) != 0 ? VkRButton : VkLButton;
            if ((GetAsyncKeyState(button) & 0x8000) == 0 || !GetCursorPos(out var cursor))
            {
                IsDragging = false;
                return;
            }

            int x = dragStartWindow.x + cursor.x - dragStartCursor.x;
            int y = dragStartWindow.y + cursor.y - dragStartCursor.y;
            SetWindowPos(Window, IntPtr.Zero, x, y, 0, 0, SwpNoSize | SwpNoZOrder | SwpNoActivate);
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        const int GwlStyle = -16;
        const int GwlExStyle = -20;
        const long WsCaption = 0x00C00000;
        const long WsThickFrame = 0x00040000;
        const long WsMaximizeBox = 0x00010000;
        const uint MonitorDefaultToPrimary = 1;
        const uint MonitorDefaultToNearest = 2;
        const int DwmwaExtendedFrameBounds = 9;
        const uint SwpNoSize = 0x0001;
        const uint SwpNoMove = 0x0002;
        const uint SwpNoZOrder = 0x0004;
        const uint SwpNoActivate = 0x0010;
        const uint SwpFrameChanged = 0x0020;
        const int SwRestore = 9;
        const int SmSwapButton = 23;
        const int VkLButton = 0x01;
        const int VkRButton = 0x02;
        static readonly IntPtr HwndTopmost = new IntPtr(-1);
        static readonly IntPtr HwndNoTopmost = new IntPtr(-2);

        static IntPtr window;
        static long originalStyle;
        static Point dragStartCursor;
        static Point dragStartWindow;

        [StructLayout(LayoutKind.Sequential)]
        struct Point { public int x, y; }

        [StructLayout(LayoutKind.Sequential)]
        struct Rect { public int left, top, right, bottom; }

        [StructLayout(LayoutKind.Sequential)]
        struct MonitorInfo
        {
            public int size;
            public Rect monitor;
            public Rect work;
            public uint flags;
        }

        delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int command);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder name, int max);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point point, uint flags);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll", SetLastError = true)] static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll", SetLastError = true)] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool AdjustWindowRectEx(ref Rect rect, uint style, bool menu, uint exStyle);
        [DllImport("user32.dll")] static extern bool AdjustWindowRectExForDpi(ref Rect rect, uint style, bool menu, uint exStyle, uint dpi);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr64(IntPtr hwnd, int index);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong32(IntPtr hwnd, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr64(IntPtr hwnd, int index, IntPtr value);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] static extern int SetWindowLong32(IntPtr hwnd, int index, int value);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out Rect value, int size);

        /// <summary>A janela principal do Unity deste processo (classe "UnityWndClass").</summary>
        static IntPtr Window
        {
            get
            {
                if (window == IntPtr.Zero)
                    window = FindGameWindow();
                return window;
            }
        }

        static IntPtr FindGameWindow()
        {
            uint pid = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
            IntPtr found = IntPtr.Zero;
            var className = new System.Text.StringBuilder(64);
            EnumWindows((hwnd, _) =>
            {
                GetWindowThreadProcessId(hwnd, out uint owner);
                if (owner != pid || !IsWindowVisible(hwnd))
                    return true;
                className.Clear();
                GetClassName(hwnd, className, className.Capacity);
                if (className.ToString() != "UnityWndClass")
                    return true;
                found = hwnd;
                return false;
            }, IntPtr.Zero);
            return found;
        }

        static long GetStyle(IntPtr hwnd, int index)
            => IntPtr.Size == 8 ? GetWindowLongPtr64(hwnd, index).ToInt64() : (uint)GetWindowLong32(hwnd, index);

        static void SetStyle(IntPtr hwnd, int index, long value)
        {
            if (IntPtr.Size == 8)
                SetWindowLongPtr64(hwnd, index, new IntPtr(value));
            else
                SetWindowLong32(hwnd, index, unchecked((int)value));
        }

        /// <summary>DPI da janela (96 = 100%). Windows antigo ou jogo sem DPI próprio: 96.</summary>
        static uint Dpi(IntPtr hwnd)
        {
            try
            {
                uint dpi = GetDpiForWindow(hwnd);
                return dpi > 0 ? dpi : 96;
            }
            catch (EntryPointNotFoundException)
            {
                return 96;
            }
        }

        /// <summary>Retângulo da janela inteira (com borda e título) para essa área de jogo.</summary>
        static Rect OuterSize(int clientWidth, int clientHeight, long style, long exStyle, uint dpi)
        {
            var rect = new Rect { right = clientWidth, bottom = clientHeight };
            try
            {
                AdjustWindowRectExForDpi(ref rect, (uint)style, false, (uint)exStyle, dpi);
            }
            catch (EntryPointNotFoundException)
            {
                AdjustWindowRectEx(ref rect, (uint)style, false, (uint)exStyle);
            }
            return rect;
        }

        /// <summary>Retângulo visível da janela (sem as margens invisíveis do Windows 10/11).</summary>
        static Rect VisibleFrame(IntPtr hwnd)
        {
            if (DwmGetWindowAttribute(hwnd, DwmwaExtendedFrameBounds, out var frame, Marshal.SizeOf<Rect>()) == 0)
                return frame;
            GetWindowRect(hwnd, out var rect);
            return rect;
        }
#endif
    }
}
