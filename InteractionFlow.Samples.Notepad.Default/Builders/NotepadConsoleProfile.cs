using InteractionFlow.Core.Builders;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Core.Interactions;
using InteractionFlow.Samples.Notepad.Default.Entities;
using InteractionFlow.Samples.Notepad.Default.Externals;
using InteractionFlow.Standard.Builders;
using InteractionFlow.Standard.ConsoleSystem.Builders;

namespace InteractionFlow.Samples.Notepad.Default.Builders
{
    /// <summary>Console、メニュー・編集UI、共通Interactionを登録します。セッション開始とノート保存は呼び出し側が接続します。</summary>
    public sealed class NotepadConsoleProfile(bool cursor) : IScopeProfile
    {
        /// <inheritdoc/>
        public void Configure(IScopeServices builder)
        {
            ConsoleProfile.Default.Configure(builder);
            builder.Use<CursorConsoleState>();
            if (cursor)
            {
                builder.Use<CursorConsoleFrame>()
                    .UseFunction<IMenuOperation, CursorNotepadOperation>()
                    .UseFunction<INoteOperation, CursorNotepadOperation>()
                    .UseFunction<IMenuReaction, CursorNotepadReaction>()
                    .UseFunction<INoteReaction, CursorNotepadReaction>();
            }
            else
            {
                builder.UseFunction<IMenuOperation, ConsoleNotepadOperation>()
                    .UseFunction<INoteOperation, ConsoleNotepadOperation>()
                    .UseFunction<IMenuReaction, ConsoleNotepadReaction>()
                    .UseFunction<INoteReaction, ConsoleNotepadReaction>();
            }
            builder.UseInteraction<StartSession>()
                .UseInteraction<SelectAction>()
                .UseInteraction<ListNotes>()
                .UseInteraction<EditNote>()
                .UseInteraction<DeleteNote>()
                .UseInteraction<EndSession>();
        }
    }
}
