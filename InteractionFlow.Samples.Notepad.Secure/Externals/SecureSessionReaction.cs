using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Default.Entities;
using InteractionFlow.Samples.Notepad.Secure.Entities;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Secure.Externals
{
    /// <summary>認証を成立させてからセッションを状態へ反映し、結果を提示します。</summary>
    public sealed class SecureSessionReaction(IConsoleOutputPort output, SecureAccounts accounts, CursorConsoleState cursor)
        : Reaction(output, accounts), ISessionReaction
    {
        /// <summary>保持する認証情報はありません。端末側の参照を初期化します。</summary>
        public override void ForceResetMemoryState() => cursor.Reset();
        /// <summary>ユーザー選択の案内を提示します。</summary>
        public ValueTask<ReactionEnd> ShowSessionPromptAsync(CancellationToken token)
            => WriteAsync("Secure user ID (blank = Public, /exit quits):", token);
        /// <summary>認証成功時だけセッションの所有を移します。認証失敗は案内してユーザー選択へ戻します。</summary>
        public async ValueTask<ReactionEnd> ApplySessionRequestAndShowResultAsync(NotepadState state, SessionRequest request, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (request.IsDisposed) throw new ObjectDisposedException(nameof(SessionRequest));
            if (request.Intent == InputIntent.Exit) { state.RequestExit(); return await WriteAsync("Goodbye!", token); }
            if (request.Intent == InputIntent.Cancel) return await WriteAsync("Login cancelled.", token);
            if (request is not SecureSessionRequest secure) throw new ArgumentException("Secure login requires password input.", nameof(request));
            var opened = await accounts.OpenAsync(secure, token);
            if (!opened.HasValue(out var session))
                return await WriteAsync("Login failed: " + (opened.Error!.InnerException?.Message ?? opened.Error.Message), token);
            try { token.ThrowIfCancellationRequested(); state.BeginSession(session); }
            catch { session.Dispose(); throw; }
            return await WriteAsync("Logged in: " + (session.User.IsPublic ? "Public" : session.User.Name), token);
        }
        /// <summary>Storageの保持値と鍵の解放完了後、端末側に残る参照を解放して終了を提示します。</summary>
        public ValueTask<ReactionEnd> ShowSessionEndedAsync(CancellationToken token)
        {
            cursor.Reset();
            return WriteAsync("Secure session ended.", token);
        }
        private async ValueTask<ReactionEnd> WriteAsync(string text, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            using var context = new FlowContext();
            return await output.WriteLineAsync(context, text);
        }
    }
}
