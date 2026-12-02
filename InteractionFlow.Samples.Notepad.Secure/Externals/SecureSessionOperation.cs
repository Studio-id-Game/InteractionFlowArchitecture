using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Default.Externals;
using InteractionFlow.Samples.Notepad.Secure.Entities;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Secure.Externals
{
    /// <summary>ユーザー入力を再利用し、マスク付きパスワードと新規登録時の確認入力を取得します。</summary>
    public sealed class SecureSessionOperation : ConsoleNotepadOperation
    {
        private readonly IConsoleLineInputPort input;
        private readonly IConsoleOutputPort output;
        private readonly IConsoleKeyInputPort keys;
        private readonly IConsoleEnvironmentPort environment;
        private readonly SecureAccounts accounts;
        /// <summary>入力・表示・端末情報と認証情報の存在確認を接続します。</summary>
        public SecureSessionOperation(IConsoleLineInputPort input, IConsoleOutputPort output,
            IConsoleKeyInputPort keys, IConsoleEnvironmentPort environment, SecureAccounts accounts)
            : base(input, output, keys, environment, accounts)
        {
            this.input = input;
            this.output = output;
            this.keys = keys;
            this.environment = environment;
            this.accounts = accounts;
        }

        /// <summary>新規ユーザーだけ確認入力を追加します。途中の取消・終了・例外では取得済みの秘密を解放します。</summary>
        public override async ValueTask<SessionRequest> ReadSessionRequestAsync(CancellationToken token)
        {
            var selected = await base.ReadSessionRequestAsync(token);
            if (selected.Intent != InputIntent.Submit) return selected;
            var user = selected.User!;
            selected.Dispose();
            var existence = await accounts.ExistsAsync(user, token);
            if (!existence.HasValue(out var exists))
            {
                await WriteAsync("Cannot open account: " + (existence.Error!.InnerException?.Message ?? existence.Error.Message), true, token);
                return new SessionRequest(InputIntent.Cancel);
            }
            SecretPassword? password = null;
            SecretPassword? confirmation = null;
            var transferred = false;
            try
            {
                var first = await ReadPasswordAsync(exists ? "Password:" : "New password:", token);
                password = first.Password;
                if (first.Intent != InputIntent.Submit) return new SessionRequest(first.Intent);
                if (!exists)
                {
                    var second = await ReadPasswordAsync("Confirm password:", token);
                    confirmation = second.Password;
                    if (second.Intent != InputIntent.Submit) return new SessionRequest(second.Intent);
                }
                var result = new SecureSessionRequest(user, password!, confirmation);
                transferred = true;
                return result;
            }
            finally
            {
                if (!transferred) { password?.Dispose(); confirmation?.Dispose(); }
            }
        }

        private async ValueTask<(InputIntent Intent, SecretPassword? Password)> ReadPasswordAsync(string prompt, CancellationToken token)
        {
            await WriteAsync(prompt, true, token);
            using var context = new FlowContext();
            using var registration = token.Register(context.Cancellation.Cancel);
            if (environment.IsInputRedirected)
            {
                while (true)
                {
                    var line = await input.ReadLineAsync(context);
                    if (line is null) return (InputIntent.Exit, null);
                    if (line.Length is >= 1 and <= SecretPassword.MaxLength) return (InputIntent.Submit, new SecretPassword(line));
                    await WriteAsync("Password must contain 1-1024 characters. Try again:", true, token);
                }
            }
            var buffer = new char[SecretPassword.MaxLength];
            var length = 0;
            try
            {
                while (true)
                {
                    var key = await keys.ReadKeyAsync(context);
                    if (key.Key == ConsoleKey.Escape) { await WriteAsync("", true, token); return (InputIntent.Cancel, null); }
                    if (key.Key == ConsoleKey.Q && (key.Modifiers & ConsoleModifiers.Control) != 0)
                    { await WriteAsync("", true, token); return (InputIntent.Exit, null); }
                    if (key.Key == ConsoleKey.Enter)
                    {
                        await WriteAsync("", true, token);
                        if (length != 0) return (InputIntent.Submit, new SecretPassword(buffer.AsSpan(0, length)));
                        await WriteAsync("Password cannot be empty. Try again:", true, token);
                    }
                    else if (key.Key == ConsoleKey.Backspace && length > 0)
                    {
                        var count = length >= 2 && char.IsLowSurrogate(buffer[length - 1]) && char.IsHighSurrogate(buffer[length - 2]) ? 2 : 1;
                        for (var index = 0; index < count; index++)
                        {
                            buffer[--length] = '\0';
                            await WriteAsync("\b \b", false, token);
                        }
                    }
                    else if (!char.IsControl(key.KeyChar) && key.KeyChar != '\0' && (key.Modifiers & ConsoleModifiers.Control) == 0)
                    {
                        if (length == buffer.Length)
                        {
                            await WriteAsync("\nPassword exceeds the length limit. Login cancelled.", true, token);
                            return (InputIntent.Cancel, null);
                        }
                        buffer[length++] = key.KeyChar;
                        await WriteAsync("*", false, token);
                    }
                }
            }
            finally { CryptographicOperations.ZeroMemory(MemoryMarshal.AsBytes(buffer.AsSpan())); }
        }

        private async ValueTask WriteAsync(string text, bool newline, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            using var context = new FlowContext();
            var end = newline ? await output.WriteLineAsync(context, text) : await output.WriteAsync(context, text);
            end.Result.ThrowIfError();
        }
    }
}
