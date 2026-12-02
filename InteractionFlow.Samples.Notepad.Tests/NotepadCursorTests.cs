using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.Interactions;
using InteractionFlow.Samples.Notepad.Core.SystemFlows;
using InteractionFlow.Samples.Notepad.Default.Entities;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.Notepad.Tests
{
    public sealed class NotepadCursorTests
    {
        private static readonly NoteKey Key = new(UserId.Public, "note");
        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact]
        public async Task CursorFunctionsRunTheUnchangedApplicationThroughCreateAndEdit()
        {
            var terminal = new CursorTestTerminal();
            terminal.Keys.Lines.Enqueue("");
            terminal.Keys.Lines.Enqueue("note");
            terminal.Enqueue(ConsoleKey.DownArrow); terminal.Enqueue(ConsoleKey.Enter); // Create
            terminal.Type("Title"); terminal.Enqueue(ConsoleKey.Enter); terminal.Type("本文"); terminal.Enqueue(ConsoleKey.F2);
            terminal.Enqueue(ConsoleKey.DownArrow); terminal.Enqueue(ConsoleKey.DownArrow); terminal.Enqueue(ConsoleKey.Enter); // Edit
            terminal.Enqueue(ConsoleKey.Enter); // Target
            terminal.Enqueue(ConsoleKey.End); terminal.Type("!"); terminal.Enqueue(ConsoleKey.F2);
            terminal.Enqueue(ConsoleKey.End); terminal.Enqueue(ConsoleKey.Enter); // Exit
            var env = new NotepadTestEnvironment();
            var application = new NotepadApplication(
                new StartSession(terminal.Operation, terminal.Reaction, env.Exception, env.Cancel),
                new SelectAction(terminal.Operation, terminal.Reaction, env.Exception, env.Cancel),
                new ListNotes(env.Storage, terminal.Operation, terminal.Reaction, env.Exception, env.Cancel),
                new EditNote(env.Storage, terminal.Operation, terminal.Reaction, env.Exception, env.Cancel),
                new DeleteNote(env.Storage, terminal.Operation, terminal.Reaction, env.Exception, env.Cancel),
                new EndSession(env.Storage, terminal.Reaction, env.Exception, env.Cancel));
            using var context = new FlowContext().With(env.State);

            var end = await application.ExecuteAsync(context);

            Assert.False(end.HasException, end.Exception?.ToString());
            Assert.Equal("Title!", env.Storage.Saved[Key].Title);
            Assert.Equal("本文", env.Storage.Saved[Key].Text);
            Assert.Equal(2, env.Storage.Writes);
            Assert.All(env.Storage.Entries, entry => Assert.Null(entry.Value));
            Assert.Empty(env.Storage);
            Assert.Empty(terminal.Keys.Queue);
        }

        [Fact]
        public async Task ReadingAKeyDoesNotChangeContentOrCaretBeforeReaction()
        {
            var terminal = new CursorTestTerminal();
            var draft = new NoteDraft(Key);
            await terminal.Reaction.ShowDraftAsync(draft, Token);
            terminal.Type("A");
            var command = await terminal.Operation.ReadEditCommandAsync(draft, Token);
            Assert.Equal("", draft.Content.Title);
            Assert.Equal(0, terminal.State.Column);

            var end = await terminal.Reaction.ApplyEditCommandAndShowResultAsync(draft, command, Token);

            Assert.False(end.HasException);
            Assert.Equal("A", draft.Content.Title);
            Assert.Equal(1, terminal.State.Column);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ListDismissalDrawsTheProvidedNotesWithoutPriorReaction(bool empty)
        {
            var terminal = new CursorTestTerminal();
            NoteSummary[] notes = empty ? [] : [new NoteSummary(Key, "Current title")];
            terminal.Keys.ReadOverride = _ =>
            {
                Assert.Contains(terminal.Output.Rows.Values,
                    row => row.Contains(empty ? "No notes available." : "note: Current title", StringComparison.Ordinal));
                return new ValueTask<ConsoleKeyInfo>(new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false));
            };

            var intent = await terminal.Operation.ReadListDismissalAsync(notes, Token);

            Assert.Equal(InputIntent.Submit, intent);
            Assert.Equal(1, terminal.Keys.KeyReads);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        public async Task InitialNoteListAndFirstInputFrameHaveTheSameLayout(bool empty, bool unreadable)
        {
            var terminal = new CursorTestTerminal();
            NoteSummary[] notes = empty ? [] : [new NoteSummary(Key,
                unreadable ? new InvalidOperationException("unreadable") : "Current title")];
            var shown = await terminal.Reaction.ShowNotesAsync(notes, Token);
            Assert.False(shown.HasException);
            var rows = terminal.Output.Rows.OrderBy(pair => pair.Key).ToArray();
            var cursor = terminal.Output.Cursor;
            terminal.Keys.ReadOverride = _ =>
            {
                Assert.Equal(rows, terminal.Output.Rows.OrderBy(pair => pair.Key).ToArray());
                Assert.Equal(cursor, terminal.Output.Cursor);
                return new ValueTask<ConsoleKeyInfo>(new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false));
            };

            Assert.Equal(InputIntent.Submit, await terminal.Operation.ReadListDismissalAsync(notes, Token));
        }

        [Fact]
        public async Task SplitJoinAndTabNeverMergeTitleWithBody()
        {
            var terminal = new CursorTestTerminal();
            var draft = new NoteDraft(Key, new NoteContent("title", "ab\ncd"));
            await terminal.Reaction.ShowDraftAsync(draft, Token);
            await KeyAsync(terminal, draft, ConsoleKey.Enter); // body start
            await KeyAsync(terminal, draft, ConsoleKey.Backspace);
            Assert.Equal("title", draft.Content.Title);
            Assert.Equal("ab\ncd", draft.Content.Text);
            await KeyAsync(terminal, draft, ConsoleKey.End);
            await KeyAsync(terminal, draft, ConsoleKey.Delete); // abcd
            Assert.Equal("abcd", draft.Content.Text);
            await KeyAsync(terminal, draft, ConsoleKey.Enter); // ab / cd
            await KeyAsync(terminal, draft, ConsoleKey.Backspace); // abcd
            await KeyAsync(terminal, draft, ConsoleKey.Tab);
            Assert.Equal("ab    cd", draft.Content.Text);
            Assert.Equal("title", draft.Content.Title);
        }

        [Fact]
        public async Task GraphemeMovementAndDeletionDoNotSplitEmojiOrCombiningMarks()
        {
            var terminal = new CursorTestTerminal();
            var draft = new NoteDraft(Key, new NoteContent("A😀e\u0301中", ""));
            await terminal.Reaction.ShowDraftAsync(draft, Token);
            await KeyAsync(terminal, draft, ConsoleKey.End);
            await KeyAsync(terminal, draft, ConsoleKey.LeftArrow);
            await KeyAsync(terminal, draft, ConsoleKey.Backspace);
            Assert.Equal("A😀中", draft.Content.Title);
            await KeyAsync(terminal, draft, ConsoleKey.LeftArrow);
            await KeyAsync(terminal, draft, ConsoleKey.Delete);
            Assert.Equal("A中", draft.Content.Title);
            Assert.Equal(1, terminal.State.Column);
        }

        [Fact]
        public async Task SurrogatePairIsInsertedOnlyWhenBothCharactersHaveArrived()
        {
            var terminal = new CursorTestTerminal();
            var draft = new NoteDraft(Key);
            await terminal.Reaction.ShowDraftAsync(draft, Token);
            await KeyAsync(terminal, draft, ConsoleKey.A, '\ud83d');
            Assert.Equal("", draft.Content.Title);
            await KeyAsync(terminal, draft, ConsoleKey.A, '\ude00');
            Assert.Equal("😀", draft.Content.Title);
            await KeyAsync(terminal, draft, ConsoleKey.Backspace);
            Assert.Equal("", draft.Content.Title);
        }

        [Fact]
        public async Task InvalidEditKeepsCaretAndContentAndAllowsTheNextEdit()
        {
            var terminal = new CursorTestTerminal();
            var draft = new NoteDraft(Key, new NoteContent(new string('a', 200), ""));
            await terminal.Reaction.ShowDraftAsync(draft, Token);
            await KeyAsync(terminal, draft, ConsoleKey.End);
            await KeyAsync(terminal, draft, ConsoleKey.A, 'x');
            Assert.Equal(200, draft.Content.Title.Length);
            Assert.Equal(200, terminal.State.Column);
            Assert.Contains("Invalid:", terminal.Output.Rows[terminal.Environment.Size.Height - 2]);
            await KeyAsync(terminal, draft, ConsoleKey.Backspace);
            Assert.Equal(199, draft.Content.Title.Length);
            Assert.Equal(199, terminal.State.Column);
        }

        [Fact]
        public async Task ScrollAndResizeKeepTheCaretWithinTheViewport()
        {
            var terminal = new CursorTestTerminal();
            var text = string.Join("\n", Enumerable.Repeat(new string('日', 60), 25));
            var draft = new NoteDraft(Key, new NoteContent("title", text));
            await terminal.Reaction.ShowDraftAsync(draft, Token);
            await KeyAsync(terminal, draft, ConsoleKey.End, control: true);
            Assert.True(terminal.State.Top > 0);
            Assert.True(terminal.State.Left > 0);
            terminal.Environment.Size = (24, 8);
            await KeyAsync(terminal, draft, ConsoleKey.PageUp);
            Assert.InRange(terminal.Output.Cursor.Left, 4, 22);
            Assert.InRange(terminal.Output.Cursor.Top, 1, 5);
            await KeyAsync(terminal, draft, ConsoleKey.Home, control: true);
            Assert.Equal(0, terminal.State.Top);
            Assert.Equal(0, terminal.State.Left);
        }

        [Fact]
        public async Task SaveFailurePreservesCursorAndContentAndSupportsRetry()
        {
            var terminal = new CursorTestTerminal();
            var draft = new NoteDraft(Key, new NoteContent("title", "body"));
            await terminal.Reaction.ShowDraftAsync(draft, Token);
            await KeyAsync(terminal, draft, ConsoleKey.End);
            await KeyAsync(terminal, draft, ConsoleKey.F2);
            Assert.Equal(DraftStatus.SaveRequested, draft.Status);
            var end = await terminal.Reaction.ApplySaveResultAndShowResultAsync(draft, new InvalidOperationException("failed"), Token);
            Assert.False(end.HasException);
            Assert.Equal(DraftStatus.Editing, draft.Status);
            Assert.Equal(5, terminal.State.Column);
            Assert.Equal("title", draft.Content.Title);
            await KeyAsync(terminal, draft, ConsoleKey.S, control: true);
            await terminal.Reaction.ApplySaveResultAndShowResultAsync(draft, InteractionFlow.Core.ResultAPI.Entities.Result.Success, Token);
            Assert.Equal(DraftStatus.Saved, draft.Status);
            Assert.Throws<InvalidOperationException>(() => terminal.State.EnsureDraft(draft));
        }

        [Fact]
        public async Task SelectionScrollsAndDeleteDefaultsToNo()
        {
            var terminal = new CursorTestTerminal();
            using var session = new NotepadSession(UserId.Public);
            var notes = Enumerable.Range(0, 30).Select(index => new NoteSummary(new(UserId.Public, "note" + index), "title")).ToArray();
            terminal.Enqueue(ConsoleKey.End);
            terminal.Enqueue(ConsoleKey.Enter);
            var selected = await terminal.Operation.ReadExistingNoteAsync(session, notes, Token);
            Assert.Equal(notes[^1].Key, selected.Key);
            terminal.Enqueue(ConsoleKey.Enter);
            Assert.Equal(InputIntent.Cancel, await terminal.Operation.ReadDeleteConfirmationAsync(Key, Token));
            terminal.Enqueue(ConsoleKey.DownArrow); terminal.Enqueue(ConsoleKey.Enter);
            Assert.Equal(InputIntent.Submit, await terminal.Operation.ReadDeleteConfirmationAsync(Key, Token));
            terminal.Enqueue(ConsoleKey.Escape);
            Assert.Equal(NotepadAction.Exit, await terminal.Operation.ReadActionAsync(session, Token));
        }

        [Theory]
        [InlineData("clear")]
        [InlineData("position")]
        [InlineData("write")]
        public async Task FailedSelectionDrawingNeverStartsKeyInput(string failure)
        {
            var terminal = new CursorTestTerminal();
            terminal.Output.FailAt = failure;
            using var session = new NotepadSession(UserId.Public);
            await Assert.ThrowsAnyAsync<Exception>(async () => await terminal.Operation.ReadActionAsync(session, Token));
            Assert.Equal(0, terminal.Keys.KeyReads);
        }

        [Fact]
        public async Task CancelledKeyReadFinishesBeforeReturningAndDoesNotChangeTheDraft()
        {
            var terminal = new CursorTestTerminal();
            var draft = new NoteDraft(Key);
            await terminal.Reaction.ShowDraftAsync(draft, Token);
            var finished = false;
            terminal.Keys.ReadOverride = async context =>
            {
                try { await Task.Delay(Timeout.Infinite, context.Cancellation.GetToken()); return default; }
                finally { finished = true; }
            };
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Token);
            var reading = terminal.Operation.ReadEditCommandAsync(draft, cancellation.Token).AsTask();
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => reading);
            Assert.True(finished);
            Assert.Equal("", draft.Content.Title);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void RedirectedOrTooSmallTerminalIsRejected(bool redirected)
        {
            var terminal = new CursorTestTerminal();
            terminal.Environment.IsOutputRedirected = redirected;
            terminal.Environment.Size = redirected ? (40, 10) : (23, 7);
            Assert.Throws<NotSupportedException>(() => terminal.Frame.GetSize());
        }

        [Fact]
        public void CellClippingDoesNotSplitWideCharactersOrPrintEscapeControls()
        {
            Assert.Equal(2, ConsoleTextCells.Width("e\u0301😀") - 1);
            Assert.Equal(" A ", ConsoleTextCells.Slice("日A", 1, 3));
            Assert.DoesNotContain('\u001b', ConsoleTextCells.Slice("a\u001bb", 0, 5));
            Assert.Equal(2, ConsoleTextCells.Width("👩‍💻"));
        }

        private static async Task KeyAsync(CursorTestTerminal terminal, NoteDraft draft, ConsoleKey key, char value = '\0', bool control = false)
        {
            terminal.Enqueue(key, value, control);
            var command = await terminal.Operation.ReadEditCommandAsync(draft, Token);
            var end = await terminal.Reaction.ApplyEditCommandAndShowResultAsync(draft, command, Token);
            Assert.False(end.HasException, end.Exception?.ToString());
        }
    }
}
