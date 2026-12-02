using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Core.Interactions;
using InteractionFlow.Samples.Notepad.Core.SystemFlows;
using InteractionFlow.Samples.Notepad.Default.Entities;
using InteractionFlow.Samples.Notepad.Default.Externals;
using InteractionFlow.Samples.Notepad.Secure.Externals;
using InteractionFlow.Standard.Builders;
using InteractionFlow.Standard.ConsoleSystem.Builders;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Secure
{
    /// <summary>共通フローとDefaultの編集UIへ、認証・暗号化保存を接続します。</summary>
    internal static class Program
    {
        /// <summary>UIと認証・保存を構成し、資源の寿命を所有して実行します。</summary>
        private static async Task<int> Main(string[] args)
        {
            Console.InputEncoding = new UTF8Encoding(false, true);
            Console.OutputEncoding = new UTF8Encoding(false);
            if (args.Length > 1 || (args.Length == 1 && args[0] is not ("--line" or "--cursor" or "--auto")))
            { Console.Error.WriteLine("Usage: Notepad.Secure [--auto|--line|--cursor]"); return 2; }
            var redirected = Console.IsInputRedirected || Console.IsOutputRedirected;
            var cursor = args.Length == 1 && args[0] == "--cursor"
                || (!redirected && (args.Length == 0 || args[0] == "--auto"));
            if (cursor && redirected)
            { Console.Error.WriteLine("Cursor UI requires an interactive terminal. Use --line."); return 2; }
            if (!AesGcm.IsSupported) { Console.Error.WriteLine("AES-GCM is not supported on this platform."); return 2; }
            var builder = new ScopeBuilder();
            builder.Apply(ConsoleProfile.Default)
                .Use<SecurePaths>().Use<CredentialSerializer>().Use<CredentialFiles>().Use<SecureAccounts>()
                .Use<CursorConsoleState>()
                .UseFunction<ISessionOperation, SecureSessionOperation>()
                .UseFunction<ISessionReaction, SecureSessionReaction>();
            if (cursor)
                builder.Use<CursorConsoleFrame>()
                    .UseFunction<IMenuOperation, CursorNotepadOperation>()
                    .UseFunction<INoteOperation, CursorNotepadOperation>()
                    .UseFunction<IMenuReaction, CursorNotepadReaction>()
                    .UseFunction<INoteReaction, CursorNotepadReaction>();
            else
                builder.UseFunction<IMenuOperation, ConsoleNotepadOperation>()
                    .UseFunction<INoteOperation, ConsoleNotepadOperation>()
                    .UseFunction<IMenuReaction, ConsoleNotepadReaction>()
                    .UseFunction<INoteReaction, ConsoleNotepadReaction>();
            builder.UseFunction<INoteStorage, SecureNoteStorage>()
                .UseInteraction<StartSession>().UseInteraction<SelectAction>().UseInteraction<ListNotes>()
                .UseInteraction<EditNote>().UseInteraction<DeleteNote>().UseInteraction<EndSession>();
            using var scope = builder.BuildScope();
            using var application = scope.BuildSystemFlow<NotepadApplication, IFlowContext>();
            using var state = new NotepadState();
            using var context = new FlowContext().With(state);
            using var binding = scope.GetRequiredService<IConsoleCancellationBindingPort>().Bind(context);
            var end = await application.ExecuteAsync(context);
            return end.HasException ? 1 : 0;
        }
    }
}
