using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Core.SystemFlows;
using InteractionFlow.Samples.Notepad.Default.Builders;
using InteractionFlow.Samples.Notepad.Default.Externals;
using InteractionFlow.Standard.Builders;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using Microsoft.Extensions.DependencyInjection;
using System.IO;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Default
{
    /// <summary>共通フローへ通常版のConsole入力・応答・ファイル保存を接続します。</summary>
    internal static class Program
    {
        /// <summary>DIとCtrl+Cを接続して実行します。失敗時は終了コード1を返します。</summary>
        private static async Task<int> Main(string[] args)
        {
            if (!NotepadConsoleStartup.TryConfigure(args, "Notepad.Default", out var cursor)) return 2;
            var builder = new ScopeBuilder();
            builder.Apply(new NotepadConsoleProfile(cursor));
            if (cursor)
                builder.UseFunction<ISessionOperation, CursorNotepadOperation>()
                    .UseFunction<ISessionReaction, CursorNotepadReaction>();
            else
                builder.UseFunction<ISessionOperation, ConsoleNotepadOperation>()
                    .UseFunction<ISessionReaction, ConsoleNotepadReaction>();
            builder.Use<ISerializerPort<Stream, NoteContent>, NoteTextSerializer>()
                .Use<NoteFiles>()
                .UseFunction<INoteStorage, FileNoteStorage>();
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
