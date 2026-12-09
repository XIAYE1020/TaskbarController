using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace OledTaskbar
{
    public sealed class AwakeController : IDisposable
    {
        const uint Continuous = 0x80000000;
        const uint SystemRequired = 0x00000001;
        const uint DisplayRequired = 0x00000002;

        [StructLayout(LayoutKind.Sequential)]
        struct MouseInput
        {
            public int X, Y;
            public uint Data, Flags, Time;
            public UIntPtr ExtraInfo;
        }

        // MOUSEINPUT is the largest member of the native INPUT union.
        [StructLayout(LayoutKind.Sequential)]
        struct Input { public uint Type; public MouseInput Mouse; }

        [StructLayout(LayoutKind.Sequential)]
        struct LastInput { public uint Size, Time; }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern uint SetThreadExecutionState(uint flags);
        [DllImport("user32.dll", SetLastError = true)]
        static extern uint SendInput(uint count, Input[] inputs, int size);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool GetLastInputInfo(ref LastInput info);
        [DllImport("user32.dll", SetLastError = true)]
        static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder value, uint size, out uint needed);
        [DllImport("user32.dll")]
        static extern bool CloseDesktop(IntPtr desktop);
        [DllImport("wtsapi32.dll", SetLastError = true)]
        static extern bool WTSQuerySessionInformation(IntPtr server, int session, int infoClass, out IntPtr buffer, out uint size);
        [DllImport("wtsapi32.dll")]
        static extern void WTSFreeMemory(IntPtr buffer);

        public bool Active { get; private set; }

        public static bool ShouldKeepAwake(bool enabled, bool? internalDisplay, bool stable, bool unlocked)
        {
            return enabled && internalDisplay == false && stable && unlocked;
        }

        public static bool IsUserDesktop()
        {
            IntPtr buffer;
            uint size;
            if (!WTSQuerySessionInformation(IntPtr.Zero, -1, 8, out buffer, out size)) return false;
            try
            {
                // WTS_CURRENT_SESSION / WTSConnectState. A disconnected remote session can still expose Default.
                if (size < sizeof(int) || Marshal.ReadInt32(buffer) != 0) return false;
            }
            finally { WTSFreeMemory(buffer); }
            IntPtr desktop = OpenInputDesktop(0, false, 1); // DESKTOP_READOBJECTS
            if (desktop == IntPtr.Zero) return false;
            try
            {
                uint needed;
                StringBuilder name = new StringBuilder(256);
                return GetUserObjectInformation(desktop, 2, name, (uint)(name.Capacity * 2), out needed) &&
                    string.Equals(name.ToString(), "Default", StringComparison.OrdinalIgnoreCase);
            }
            finally { CloseDesktop(desktop); }
        }

        public static uint IdleMilliseconds()
        {
            LastInput info = new LastInput { Size = (uint)Marshal.SizeOf(typeof(LastInput)) };
            if (!GetLastInputInfo(ref info)) throw new Win32Exception(Marshal.GetLastWin32Error());
            return unchecked((uint)Environment.TickCount - info.Time);
        }

        public void Update(bool enabled, bool? internalDisplay, bool stable)
        {
            bool unlocked = enabled && IsUserDesktop();
            bool wanted = ShouldKeepAwake(enabled, internalDisplay, stable, unlocked);
            if (!wanted) { Release(); return; }
            try
            {
                if (!Active)
                {
                    if (SetThreadExecutionState(Continuous | SystemRequired | DisplayRequired) == 0)
                        throw new Win32Exception(Marshal.GetLastWin32Error(), "无法请求屏幕常亮");
                    Active = true;
                }
                if (IdleMilliseconds() >= 15000)
                {
                    // A zero-distance mouse event refreshes idle time without moving the pointer or pressing a key.
                    Input[] input = { new Input { Mouse = new MouseInput { Flags = 1 } } };
                    if (SendInput(1, input, Marshal.SizeOf(typeof(Input))) != 1)
                        throw new InvalidOperationException("无法刷新空闲计时，请检查当前桌面是否允许输入");
                }
            }
            catch { Release(); throw; }
        }

        public void Release()
        {
            if (!Active) return;
            if (SetThreadExecutionState(Continuous) == 0)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "无法释放屏幕常亮请求");
            Active = false;
        }

        public void Dispose() { Release(); }

        public static string SelfTest()
        {
            if (Marshal.SizeOf(typeof(Input)) != (IntPtr.Size == 8 ? 40 : 28))
                throw new Exception("Input layout failed");
            bool?[] displays = { true, false, null };
            int cases = 0;
            foreach (bool? display in displays)
                foreach (bool enabled in new[] { false, true })
                    foreach (bool stable in new[] { false, true })
                        foreach (bool unlocked in new[] { false, true })
                        {
                            bool expected = enabled && display.HasValue && !display.Value && stable && unlocked;
                            if (ShouldKeepAwake(enabled, display, stable, unlocked) != expected)
                                throw new Exception("Keep-awake policy failed");
                            cases++;
                        }
            return "PASS: input layout and " + cases + " keep-awake policy cases.";
        }
    }
}
