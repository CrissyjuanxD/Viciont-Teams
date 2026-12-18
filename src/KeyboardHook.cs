using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace ViciontTems
{
    // Se instala en el hilo de Windows Forms. El filtro y los controles se
    // actualizan en ese mismo hilo, sin bloqueos ni trabajo de disco en el hook.
    internal sealed class KeyboardHook : IDisposable
    {
        const int WH_KEYBOARD_LL = 13;
        const int WM_KEYDOWN = 0x100, WM_KEYUP = 0x101;
        const int WM_SYSKEYDOWN = 0x104, WM_SYSKEYUP = 0x105;
        readonly KeyFilter filter = new KeyFilter();
        readonly HookProc callback;
        IntPtr handle;
        bool active;

        public KeyboardHook() { callback = OnKey; }

        public void Apply(bool enabled, bool[] selected)
        {
            if (!enabled)
            {
                Stop();
                return;
            }
            filter.Configure(selected);
            if (handle == IntPtr.Zero)
            {
                handle = SetWindowsHookExW(WH_KEYBOARD_LL, callback, GetModuleHandleW(null), 0);
                if (handle == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            active = true;
        }

        void Stop()
        {
            active = false;
            filter.Reset();
            if (handle == IntPtr.Zero) return;
            if (!UnhookWindowsHookEx(handle))
            {
                int error = Marshal.GetLastWin32Error();
                // ERROR_INVALID_HOOK_HANDLE si Windows ya retiró el hook.
                if (error != 1404) throw new Win32Exception(error);
            }
            handle = IntPtr.Zero;
        }

        public void Dispose()
        {
            try { Stop(); }
            catch (Win32Exception) { /* Cierre del proceso. El filtro ya está desactivado. */ }
            GC.KeepAlive(callback);
        }

        static bool Down(int key) { return (GetAsyncKeyState(key) & 0x8000) != 0; }

        static Mod Modifiers()
        {
            // El sistema aún no ha actualizado el estado de la tecla actual.
            // Los modificadores anteriores sí se pueden consultar aquí.
            Mod value = 0;
            if (Down(0x11)) value |= Mod.Ctrl;
            if (Down(0x10)) value |= Mod.Shift;
            if (Down(0x12)) value |= Mod.Alt;
            if (Down(0x5B) || Down(0x5C)) value |= Mod.Win;
            return value;
        }

        IntPtr OnKey(int code, IntPtr wParam, IntPtr lParam)
        {
            if (active && code == 0)
            {
                int message = unchecked((int)wParam.ToInt64());
                bool up = message == WM_KEYUP || message == WM_SYSKEYUP;
                if (up || message == WM_KEYDOWN || message == WM_SYSKEYDOWN)
                {
                    int key = Marshal.ReadInt32(lParam); // vkCode al inicio de KBDLLHOOKSTRUCT.
                    if (filter.Candidate(key) &&
                        filter.Block(key, up, up ? 0 : Modifiers(), !up && Down(key)))
                        return new IntPtr(1);
                }
            }
            return CallNextHookEx(handle, code, wParam, lParam);
        }

        delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        static extern IntPtr SetWindowsHookExW(int id, HookProc proc, IntPtr module, uint thread);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")]
        static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int key);
        [DllImport("kernel32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        static extern IntPtr GetModuleHandleW(string name);
    }
}
