using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Entities.Architectures;
using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Default.Externals
{
    /// <summary>入力をCoreのデータ規則へ適用し、結果をStandardのConsole出力へ接続します。</summary>
    public class ConsoleNotepadReaction(IConsoleOutputPort output, params IDependencyNode[] dependency)
        : Reaction([output, .. dependency]), ISessionReaction, IMenuReaction, INoteReaction
    {
        private const string EditPrompt = "Edit: /title TEXT | /text | /save | /cancel | /exit";
        /// <summary>保持する表示状態はありません。</summary>
        public override void ForceResetMemoryState() { }
        /// <summary>ユーザー入力の案内を提示します。</summary>
        public ValueTask<ReactionEnd> ShowSessionPromptAsync(CancellationToken token)
            => WriteAsync("User ID (blank = Public, /exit quits):", token);

        /// <summary>認証を行わずユーザーのセッションを開始し、取消・終了の意図も反映します。</summary>
        public ValueTask<ReactionEnd> ApplySessionRequestAndShowResultAsync(NotepadState state, SessionRequest request, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (request.IsDisposed) throw new ObjectDisposedException(nameof(SessionRequest));
            if (request.Intent == InputIntent.Exit)
            {
                state.RequestExit();
                return WriteAsync("Goodbye!", token);
            }
            if (request.Intent == InputIntent.Cancel) return WriteAsync("Login cancelled.", token);
            var session = new NotepadSession(request.User!);
            try { state.BeginSession(session); }
            catch { session.Dispose(); throw; }
            return WriteAsync("Logged in: " + UserName(session.User), token);
        }
        /// <summary>資源解放の完了を提示します。</summary>
        public virtual ValueTask<ReactionEnd> ShowSessionEndedAsync(CancellationToken token) => WriteAsync("Session ended.", token);
        /// <summary>現在のユーザーと操作一覧を提示します。</summary>
        public ValueTask<ReactionEnd> ShowMenuAsync(NotepadSession session, CancellationToken token)
        {
            session.EnsureActive();
            return WriteAsync($"\n# Notepad — {UserName(session.User)}\n[1] List  [2] Create  [3] Edit  [4] Delete  [5] Switch  [0] Exit", token);
        }
        /// <summary>選択を状態へ反映して結果を提示します。</summary>
        public ValueTask<ReactionEnd> ApplyActionAndShowResultAsync(NotepadState state, NotepadAction action, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            state.SelectAction(action);
            return WriteAsync(action switch
            {
                NotepadAction.None => "Choose an action from 0 to 5.",
                NotepadAction.Exit => "Goodbye!",
                _ => "Action: " + action
            }, token);
        }
        /// <summary>保存済み一覧または一覧取得の失敗を提示します。</summary>
        public virtual ValueTask<ReactionEnd> ShowNotesAsync(Result<NoteSummary[]> notes, CancellationToken token)
        {
            if (!notes.HasValue(out var items)) return ShowFailureAsync(notes.Error!, token);
            var text = new StringBuilder("# Notes\n");
            for (var index = 0; index < items.Length; index++)
            {
                var title = items[index].Title.HasValue(out var value) ? value : "[Unreadable]";
                text.AppendLine($"[{index + 1}] {items[index].Key.Id}: {title}");
            }
            if (items.Length == 0) text.AppendLine("No notes available.");
            return WriteAsync(text.ToString().TrimEnd(), token);
        }
        /// <summary>新規IDの入力案内を提示します。</summary>
        public ValueTask<ReactionEnd> ShowNewNotePromptAsync(CancellationToken token)
            => WriteAsync("New note ID (blank cancels, /exit quits):", token);
        /// <summary>下書きの現在の内容と操作方法を提示します。</summary>
        public virtual ValueTask<ReactionEnd> ShowDraftAsync(NoteDraft draft, CancellationToken token)
            => WriteAsync($"# Draft: {draft.Key.Id}\nTitle: {draft.Content.Title}\nBody:\n{draft.Content.Text}\n{EditPrompt}", token);
        /// <summary>入力を下書きへ反映します。不正な内容は元の下書きを維持して案内します。</summary>
        public virtual ValueTask<ReactionEnd> ApplyEditCommandAndShowResultAsync(NoteDraft draft, NoteDraft.EditCommand command, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            try { draft.Apply(command); }
            catch (ArgumentException error) { return WriteAsync($"Invalid content: {error.Message}\n{EditPrompt}", token); }
            return WriteAsync(draft.Status switch
            {
                DraftStatus.SaveRequested => "Saving...",
                DraftStatus.Cancelled => "Draft cancelled. Nothing saved.",
                DraftStatus.ExitRequested => "Draft discarded.",
                _ => "Draft updated.\n" + EditPrompt
            }, token);
        }
        /// <summary>保存の成否を下書きへ反映します。保存成立後のキャンセルでも保存済み状態を維持します。</summary>
        public virtual ValueTask<ReactionEnd> ApplySaveResultAndShowResultAsync(NoteDraft draft, Result result, CancellationToken token)
        {
            draft.CompleteSave(result.IsSuccess);
            return WriteAsync(result.IsSuccess ? "Saved: " + draft.Key.Id
                : $"Save failed: {ErrorMessage(result)}\n{EditPrompt}", token);
        }
        /// <summary>対象と削除確認を提示します。</summary>
        public ValueTask<ReactionEnd> ShowDeleteConfirmationAsync(NoteKey key, CancellationToken token)
            => WriteAsync($"Delete '{key.Id}'? Enter yes or no (blank = no):", token);
        /// <summary>成立済みの削除結果または失敗を提示します。</summary>
        public ValueTask<ReactionEnd> ShowDeleteResultAsync(NoteKey key, Result result, CancellationToken token)
            => WriteAsync(result.IsSuccess ? "Deleted: " + key.Id : "Delete failed: " + ErrorMessage(result), token);
        /// <summary>契約上の失敗を提示します。表示に成功したら呼び出し元はメニューへ戻れます。</summary>
        public ValueTask<ReactionEnd> ShowFailureAsync(Result failure, CancellationToken token)
            => WriteAsync("Operation failed: " + ErrorMessage(failure), token);
        /// <summary>終了要求だけをアプリへ反映し、取消・閉じるの結果も提示します。</summary>
        public ValueTask<ReactionEnd> ApplyIntentAndShowResultAsync(NotepadState state, InputIntent intent, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (intent == InputIntent.Exit) state.RequestExit();
            return WriteAsync(intent == InputIntent.Exit ? "Goodbye!" : intent == InputIntent.Cancel ? "Cancelled." : "Closed.", token);
        }
        private static string UserName(UserId user) => user.IsPublic ? "Public" : user.Name!;
        protected static string ErrorMessage(Result result) => result.Error?.InnerException?.Message ?? result.Error?.Message ?? "Unknown failure.";
        /// <summary>Standardの出力完了を待ちます。派生実装も同じ出力契約を使います。</summary>
        protected async ValueTask<ReactionEnd> WriteAsync(string text, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            using var context = new FlowContext();
            return await output.WriteLineAsync(context, text);
        }
    }
}
