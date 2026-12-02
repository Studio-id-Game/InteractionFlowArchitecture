using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Core.ExternalPorts
{
    /// <summary>セッションの開始と、その結果の提示を実現します。</summary>
    public interface ISessionReaction : IReactionPort
    {
        /// <summary>開始の案内を提示し、完了まで待ちます。</summary>
        ValueTask<ReactionEnd> ShowSessionPromptAsync(CancellationToken token);
        /// <summary>入力を検証し、成功時だけBeginSessionで所有を移して結果を提示します。認証失敗・取消は未ログインのまま案内し、終了入力はRequestExitへ反映します。生成途中の資源は実装が解放します。</summary>
        ValueTask<ReactionEnd> ApplySessionRequestAndShowResultAsync(NotepadState state, SessionRequest request, CancellationToken token);
        /// <summary>セッションとStorageの保持値の解放が完了したことを提示します。解放自体は呼び出し元が担当します。</summary>
        ValueTask<ReactionEnd> ShowSessionEndedAsync(CancellationToken token);
    }
}
