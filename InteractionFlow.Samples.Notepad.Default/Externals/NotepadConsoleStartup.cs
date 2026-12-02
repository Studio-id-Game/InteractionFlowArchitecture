using System;
using System.Text;

namespace InteractionFlow.Samples.Notepad.Default.Externals
{
    /// <summary>Notepad系の文字コードとUI選択を設定します。失敗時は理由を標準エラーへ出力します。</summary>
    public static class NotepadConsoleStartup
    {
        /// <summary>起動引数とリダイレクト状態から、カーソルUIを使用するかを決めます。</summary>
        public static bool TryConfigure(string[] args, string applicationName, out bool cursor)
        {
            Console.InputEncoding = new UTF8Encoding(false, true);
            Console.OutputEncoding = new UTF8Encoding(false);
            cursor = false;
            if (args.Length > 1 || (args.Length == 1 && args[0] is not ("--line" or "--cursor" or "--auto")))
            {
                Console.Error.WriteLine($"Usage: {applicationName} [--auto|--line|--cursor]");
                return false;
            }
            var redirected = Console.IsInputRedirected || Console.IsOutputRedirected;
            cursor = args.Length == 1 && args[0] == "--cursor"
                || (!redirected && (args.Length == 0 || args[0] == "--auto"));
            if (cursor && redirected)
            {
                Console.Error.WriteLine("Cursor UI requires an interactive terminal. Use --line.");
                return false;
            }
            return true;
        }
    }
}
