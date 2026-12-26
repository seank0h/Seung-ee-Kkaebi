#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace SeungeeKkaebi.Network
{
    /// <summary>
    /// Windows blocks phones that look for the VR computer until its firewall allows them. This adds one rule, for the
    /// two ports of the game and for devices in the same local network only.
    /// </summary>
    public static class WindowsFirewall
    {
        public const string RuleName = "SeungeeKkaebi";

        // Windows API calls, because processes cannot be started from every kind of build.
        private const uint KeepProcessHandle = 0x40;
        private const uint NoErrorWindow = 0x400;
        private const uint WaitMilliseconds = 30000;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct ShellExecuteInfo
        {
            public int Size;
            public uint Mask;
            public IntPtr Window;
            public string Verb;
            public string File;
            public string Parameters;
            public string Directory;
            public int Show;
            public IntPtr Instance;
            public IntPtr IdList;
            public string Class;
            public IntPtr ClassKey;
            public uint HotKey;
            public IntPtr Icon;
            public IntPtr Process;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool ShellExecuteExW(ref ShellExecuteInfo info);
        [DllImport("kernel32.dll")]
        private static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);
        [DllImport("kernel32.dll")]
        private static extern bool GetExitCodeProcess(IntPtr process, out uint exitCode);
        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        public static bool IsAllowed() => RunNetsh("show rule name=\"" + RuleName + "\"", false);

        /// <summary>Windows asks for permission first. Returns false when that was refused.</summary>
        public static bool Allow() =>
            RunNetsh("add rule name=\"" + RuleName + "\" dir=in action=allow protocol=UDP localport=" +
                     DiscoveryProtocol.DefaultPort + "," + NetworkSession.DefaultPort +
                     " remoteip=localsubnet profile=any", true);

        private static bool RunNetsh(string arguments, bool asAdministrator)
        {
            var info = new ShellExecuteInfo
            {
                Size = Marshal.SizeOf(typeof(ShellExecuteInfo)),
                Mask = KeepProcessHandle | NoErrorWindow,
                Verb = asAdministrator ? "runas" : null,
                File = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "netsh.exe"),
                Parameters = "advfirewall firewall " + arguments,
            };
            if (!ShellExecuteExW(ref info) || info.Process == IntPtr.Zero)
                return false;
            try
            {
                return WaitForSingleObject(info.Process, WaitMilliseconds) == 0 &&
                       GetExitCodeProcess(info.Process, out uint exitCode) && exitCode == 0;
            }
            finally
            {
                CloseHandle(info.Process);
            }
        }
    }
}
#endif