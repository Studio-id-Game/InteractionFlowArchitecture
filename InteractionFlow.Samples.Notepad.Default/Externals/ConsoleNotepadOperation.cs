using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Entities.Architectures;
using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Default.Externals
{
    /// <summary>Standardの行入力を、ユーザー・操作・対象・編集の意味へ変換します。</summary>
    public class ConsoleNotepadOperation(IConsoleLineInputPort input, IConsoleOutputPort output,
        params IDependencyNode[] dependency)
        : Operation([input, output, .. dependency]), ISessionOperation, IMenuOperation, INoteOperation
    {
        /// <summary>保持する入力状態はありません。</summary>
        public override void ForceResetMemoryState() { }

        /// <summary>空行をPublic、名前をユーザーID、EOFと/exitを終了として取得します。</summary>
        public virtual async ValueTask<SessionRequest> ReadSessionRequestAsync(CancellationToken token)
        {
            while (true)
            {
                var line = (await ReadLineAsync(token))?.Trim();
                if (line is null || Is(line, "/exit")) return new(InputIntent.Exit);
                if (Is(line, "/cancel")) return new(InputIntent.Cancel);
                try { return new(InputIntent.Submit, line.Length == 0 ? UserId.Public : new UserId(line)); }
                catch (ArgumentException) { await HintAsync("Use 1-64 letters, digits, _ or -. User ID:", token); }
            }
        }

        /// <summary>番号または名前を操作へ変換します。空行・EOF・/exitは終了です。</summary>
        public virtual async ValueTask<NotepadAction> ReadActionAsync(NotepadSession session, CancellationToken token)
        {
            session.EnsureActive();
            var line = (await ReadLineAsync(token))?.Trim().ToLowerInvariant();
            return line switch
            {
                null or "" or "0" or "exit" or "/exit" or "/cancel" => NotepadAction.Exit,
                "1" or "list" => NotepadAction.List,
                "2" or "create" => NotepadAction.Create,
                "3" or "edit" => NotepadAction.Edit,
                "4" or "delete" => NotepadAction.Delete,
                "5" or "switch" => NotepadAction.SwitchUser,
                _ => NotepadAction.None
            };
        }

        /// <summary>新規IDを検証・正規化します。空行・/cancelは取消、EOF・/exitはアプリ終了です。</summary>
        public async ValueTask<NoteSelection> ReadNewNoteAsync(NotepadSession session, CancellationToken token)
        {
            session.EnsureActive();
            while (true)
            {
                var line = (await ReadLineAsync(token))?.Trim();
                if (line is null || Is(line, "/exit")) return new(InputIntent.Exit);
                if (line.Length == 0 || Is(line, "/cancel")) return new(InputIntent.Cancel);
                try { return new(InputIntent.Submit, new NoteKey(session.User, line)); }
                catch (ArgumentException) { await HintAsync("Use 1-64 letters, digits, _ or -. Note ID:", token); }
            }
        }

        /// <summary>一覧内のIDまたは1から始まる番号を取得します。id:で数値IDを明示できます。</summary>
        public virtual async ValueTask<NoteSelection> ReadExistingNoteAsync(NotepadSession session, IReadOnlyList<NoteSummary> notes, CancellationToken token)
        {
            session.EnsureActive();
            await HintAsync("Select note by number or ID (blank cancels, /exit quits):", token);
            while (true)
            {
                var line = (await ReadLineAsync(token))?.Trim();
                if (line is null || Is(line, "/exit")) return new(InputIntent.Exit);
                if (line.Length == 0 || Is(line, "/cancel")) return new(InputIntent.Cancel);
                NoteKey? key;
                if (line.StartsWith("id:", StringComparison.OrdinalIgnoreCase))
                    key = notes.FirstOrDefault(note => Is(note.Key.Id, line[3..]))?.Key;
                else if (int.TryParse(line, out var index) && index >= 1 && index <= notes.Count)
                    key = notes[index - 1].Key;
                else key = notes.FirstOrDefault(note => Is(note.Key.Id, line))?.Key;
                if (key != null)
                {
                    session.EnsureAccess(key);
                    return new(InputIntent.Submit, key);
                }
                await HintAsync("Select an ID or number from the list:", token);
            }
        }

        /// <summary>編集コマンドを取得します。本文は.だけの行で確定し、..は.の行になります。</summary>
        public virtual async ValueTask<NoteDraft.EditCommand> ReadEditCommandAsync(NoteDraft draft, CancellationToken token)
        {
            while (true)
            {
                var line = await ReadLineAsync(token);
                if (line is null || Is(line, "/exit")) return new NoteDraft.Exit();
                if (Is(line, "/cancel")) return new NoteDraft.Cancel();
                if (Is(line, "/save")) return new NoteDraft.Save();
                if (Is(line, "/title")) return new NoteDraft.SetTitle("");
                if (line.StartsWith("/title ", StringComparison.OrdinalIgnoreCase)) return new NoteDraft.SetTitle(line[7..]);
                if (line.StartsWith("/text ", StringComparison.OrdinalIgnoreCase)) return new NoteDraft.SetText(line[6..]);
                if (Is(line, "/text"))
                {
                    await HintAsync("Body (. ends, .. inserts '.', /cancel discards draft, /exit quits):", token);
                    var body = new StringBuilder();
                    var first = true;
                    while (true)
                    {
                        var part = await ReadLineAsync(token);
                        if (part is null || Is(part, "/exit")) return new NoteDraft.Exit();
                        if (Is(part, "/cancel")) return new NoteDraft.Cancel();
                        if (part == ".") return new NoteDraft.SetText(body.ToString());
                        if (!first) body.Append('\n');
                        body.Append(part == ".." ? "." : part);
                        first = false;
                    }
                }
                await HintAsync("Use /title TEXT, /text, /save, /cancel or /exit:", token);
            }
        }

        /// <summary>yesだけを削除許可として取得します。EOF・/exitはアプリ終了です。</summary>
        public virtual async ValueTask<InputIntent> ReadDeleteConfirmationAsync(NoteKey key, CancellationToken token)
        {
            while (true)
            {
                var line = (await ReadLineAsync(token))?.Trim();
                if (line is null || Is(line, "/exit")) return InputIntent.Exit;
                if (Is(line, "yes")) return InputIntent.Submit;
                if (line.Length == 0 || Is(line, "no") || Is(line, "/cancel")) return InputIntent.Cancel;
                await HintAsync("Enter yes or no:", token);
            }
        }

        /// <summary>一行の入力で一覧を閉じます。EOF・/exitはアプリ終了です。</summary>
        public virtual async ValueTask<InputIntent> ReadListDismissalAsync(IReadOnlyList<NoteSummary> notes, CancellationToken token)
        {
            await HintAsync("Press Enter to return (/exit quits):", token);
            var line = await ReadLineAsync(token);
            return line is null || Is(line.Trim(), "/exit") ? InputIntent.Exit : InputIntent.Submit;
        }

        private static bool Is(string value, string expected) => string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);

        private async ValueTask<string?> ReadLineAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            using var context = new FlowContext();
            using var registration = token.Register(context.Cancellation.Cancel);
            return await input.ReadLineAsync(context);
        }

        private async ValueTask HintAsync(string text, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            using var context = new FlowContext();
            var end = await output.WriteLineAsync(context, text);
            end.Result.ThrowIfError();
        }
    }
}
