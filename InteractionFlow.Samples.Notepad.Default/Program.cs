using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Core.Interactions;
using InteractionFlow.Samples.Notepad.Core.SystemFlows;
using InteractionFlow.Samples.Notepad.Default.Externals;
using InteractionFlow.Samples.Notepad.Default.Entities;
using InteractionFlow.Standard.Builders;
using InteractionFlow.Standard.ConsoleSystem.Builders;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Default
{
    /// <summary>共通フローへ通常版のConsole入力・応答・ファイル保存を接続します。</summary>
    internal static class Program
    {
        /// <summary>DIとCtrl+Cを接続して実行します。失敗時は終了コード1を返します。</summary>
        private static async Task<int> Main(string[] args)
        {
            Console.InputEncoding = new UTF8Encoding(false, true);
            Console.OutputEncoding = new UTF8Encoding(false);
            if (args.Length > 1 || (args.Length == 1 && args[0] is not ("--line" or "--cursor" or "--auto")))
            {
                Console.Error.WriteLine("Usage: Notepad.Default [--auto|--line|--cursor]");
                return 2;
            }
            var redirected = Console.IsInputRedirected || Console.IsOutputRedirected;
            var cursor = args.Length == 1 && args[0] == "--cursor"
                || (!redirected && (args.Length == 0 || args[0] == "--auto"));
            if (cursor && redirected)
            {
                Console.Error.WriteLine("Cursor UI requires an interactive terminal. Use --line.");
                return 2;
            }
            var builder = new ScopeBuilder();
            builder.Apply(ConsoleProfile.Default);
            if (cursor)
                builder.Use<CursorConsoleState>().Use<CursorConsoleFrame>()
                    .UseFunction<ISessionOperation, CursorNotepadOperation>()
                    .UseFunction<IMenuOperation, CursorNotepadOperation>()
                    .UseFunction<INoteOperation, CursorNotepadOperation>()
                    .UseFunction<ISessionReaction, CursorNotepadReaction>()
                    .UseFunction<IMenuReaction, CursorNotepadReaction>()
                    .UseFunction<INoteReaction, CursorNotepadReaction>();
            else
                builder.UseFunction<ISessionOperation, ConsoleNotepadOperation>()
                    .UseFunction<IMenuOperation, ConsoleNotepadOperation>()
                    .UseFunction<INoteOperation, ConsoleNotepadOperation>()
                    .UseFunction<ISessionReaction, ConsoleNotepadReaction>()
                    .UseFunction<IMenuReaction, ConsoleNotepadReaction>()
                    .UseFunction<INoteReaction, ConsoleNotepadReaction>();
            builder.Use<ISerializerPort<Stream, NoteContent>, NoteTextSerializer>()
                .Use<NoteFiles>()
                .UseFunction<INoteStorage, FileNoteStorage>()
                .UseInteraction<StartSession>()
                .UseInteraction<SelectAction>()
                .UseInteraction<ListNotes>()
                .UseInteraction<EditNote>()
                .UseInteraction<DeleteNote>()
                .UseInteraction<EndSession>();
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
