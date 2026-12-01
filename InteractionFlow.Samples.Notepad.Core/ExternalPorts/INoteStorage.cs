using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Notepad.Core.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Core.ExternalPorts
{
    /// <summary>KeyからEntryを生成・所有し、保存済みノートの存在とセッション中のメモリ寿命を管理します。</summary>
    /// <remarks>逐次実行を前提とします。全非同期操作は有効なセッションと所有ユーザーを検証します。
    /// GetOrCreateは未取得のEntryを生成するだけで保存しません。メモリ内の列挙は保存済み一覧ではありません。
    /// 保存・削除の失敗では既存の永続データと確定内容を維持します。キャンセルは更新成立前に観測し、
    /// 更新成立後は成功を返します。返却後にI/Oや状態更新を残しません。契約外の例外は伝播します。</remarks>
    public interface INoteStorage : IStoragePort<NoteKey, NoteEntry>
    {
        /// <summary>ユーザーの保存済み一覧を返します。タイトルの復号失敗などは各項目に保持し、一覧自体の取得失敗と区別します。</summary>
        Task<Result<NoteSummary[]>> ListAsync(NotepadSession session, CancellationToken token);
        /// <summary>重複の有無を返します。不在は成功値falseで、読み込み不能・アクセス不能は失敗です。</summary>
        Task<Result<bool>> ExistsAsync(NotepadSession session, NoteKey key, CancellationToken token);
        /// <summary>保存内容を取得し、成功時だけStorage所有のEntryへ反映します。不在も失敗として返します。</summary>
        Task<Result<NoteContent>> LoadAsync(NotepadSession session, NoteKey key, CancellationToken token);
        /// <summary>未保存のKeyに作成します。重複は失敗です。保存とEntryへの確定内容の反映まで完了して成功を返します。</summary>
        Task<Result> CreateAsync(NotepadSession session, NoteKey key, NoteContent content, CancellationToken token);
        /// <summary>既存Keyを更新します。不在は失敗です。保存とEntryへの確定内容の反映まで完了して成功を返します。</summary>
        Task<Result> UpdateAsync(NotepadSession session, NoteKey key, NoteContent content, CancellationToken token);
        /// <summary>永続データを削除した後、メモリ上のEntryがあれば解除・破棄します。不在は失敗です。</summary>
        Task<Result> DeleteAsync(NotepadSession session, NoteKey key, CancellationToken token);
    }
}
