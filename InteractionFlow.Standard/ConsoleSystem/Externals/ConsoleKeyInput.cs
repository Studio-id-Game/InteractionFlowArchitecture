using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Standard.ConsoleSystem.Externals
{
    /// <summary>キーの到着をポーリングし、入力を残さずにキャンセルできる実装です。</summary>
    public sealed class ConsoleKeyInput : ConsoleInputBase, IConsoleKeyInputPort
    {
        private const int PollIntervalMilliseconds = 20;

        /// <inheritdoc/>
        public ValueTask<ConsoleKeyInfo> ReadKeyAsync(IFlowContext context) => ReadAsync(context, ReadKeyCoreAsync);

        private static async ValueTask<ConsoleKeyInfo> ReadKeyCoreAsync(CancellationToken token)
        {
            if (Console.IsInputRedirected)
                throw new NotSupportedException("Key input requires a terminal.");

            // Windowsの行入力モードはCtrl+Sを出力停止として消費する。
            // 入力の占有中だけ外し、Ctrl+Cの処理など他の設定は維持する。
            var mode = WindowsKeyInputMode.Enter();
            var failed = false;
            try
            {
                while (true)
                {
                    token.ThrowIfCancellationRequested();
                    if (Console.KeyAvailable)
                    {
                        token.ThrowIfCancellationRequested();
                        return Console.ReadKey(intercept: true);
                    }

                    await Task.Delay(PollIntervalMilliseconds, token).ConfigureAwait(false);
                }
            }
            catch { failed = true; throw; }
            finally
            {
                try { mode?.Dispose(); }
                catch when (failed) { } // 読み取り・キャンセルの先行原因を優先する。
            }
        }

        // 公開APIを増やさず、Windows固有のモード変更をキー入力の寿命へ閉じ込める。
        private sealed class WindowsKeyInputMode(IntPtr handle, uint original) : IDisposable
        {
            private const uint EnableLineInput = 0x0002;
            private const uint EnableEchoInput = 0x0004;

            internal static WindowsKeyInputMode? Enter()
            {
                if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return null;
                var handle = GetStdHandle(-10); // STD_INPUT_HANDLE
                if (!GetConsoleMode(handle, out var original)) throw new Win32Exception(Marshal.GetLastWin32Error());
                if ((original & EnableLineInput) == 0) return null;
                // ENABLE_ECHO_INPUTはENABLE_LINE_INPUTと組でのみ有効なので、併せて外す。
                if (!SetConsoleMode(handle, original & ~(EnableLineInput | EnableEchoInput)))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                return new WindowsKeyInputMode(handle, original);
            }

            public void Dispose()
            {
                if (!SetConsoleMode(handle, original)) throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            [DllImport("kernel32.dll", SetLastError = true)]
            private static extern IntPtr GetStdHandle(int standardHandle);
            [DllImport("kernel32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            private static extern bool GetConsoleMode(IntPtr handle, out uint mode);
            [DllImport("kernel32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            private static extern bool SetConsoleMode(IntPtr handle, uint mode);
        }
    }
}
