using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Core.SystemFlows;
using InteractionFlow.Samples.Notepad.Default.Builders;
using InteractionFlow.Samples.Notepad.Default.Externals;
using InteractionFlow.Samples.Notepad.Secure.Externals;
using InteractionFlow.Standard.Builders;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Secure
{
    /// <summary>共通フローとDefaultの編集UIへ、認証・暗号化保存を接続します。</summary>
    internal static class Program
    {
        /// <summary>UIと認証・保存を構成し、資源の寿命を所有して実行します。</summary>
        private static async Task<int> Main(string[] args)
        {
            if (!NotepadConsoleStartup.TryConfigure(args, "Notepad.Secure", out var cursor)) return 2;
            if (!AesGcm.IsSupported) { Console.Error.WriteLine("AES-GCM is not supported on this platform."); return 2; }
            var builder = new ScopeBuilder();
            builder.Apply(new NotepadConsoleProfile(cursor))
                .Use<SecurePaths>().Use<CredentialSerializer>().Use<CredentialFiles>().Use<SecureAccounts>()
                .UseFunction<ISessionOperation, SecureSessionOperation>()
                .UseFunction<ISessionReaction, SecureSessionReaction>()
                .UseFunction<INoteStorage, SecureNoteStorage>();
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
