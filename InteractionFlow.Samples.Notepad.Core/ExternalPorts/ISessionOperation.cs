using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Core.ExternalPorts
{
    /// <summary>ユーザー選択や認証に必要な入力を取得します。返却後に入力処理を残しません。</summary>
    public interface ISessionOperation : IOperationPort
    {
        /// <summary>開始入力を取得します。返却値の所有は呼び出し元へ移り、開始の成否にかかわらず解放します。</summary>
        ValueTask<SessionRequest> ReadSessionRequestAsync(CancellationToken token);
    }
}
