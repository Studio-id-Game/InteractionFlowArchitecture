using InteractionFlow.Core.Externals;
using InteractionFlow.Core.Entities.Architectures;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using InteractionFlow.Standard.FileSystem.Externals;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Default.Externals
{
    /// <summary>保存済みノートと、セッション中のEntryの所有を管理します。操作は逐次実行します。</summary>
    public abstract class FileNoteStorageBase(params IDependencyNode[] dependency) : Storage<NoteKey, NoteEntry>(null, dependency), INoteStorage
    {
        /// <summary>有効なセッションに対応する永続化実装を取得します。派生型はセッションの種類も検証します。</summary>
        protected abstract FilePersistence<NoteKey, NoteContent> GetFiles(NotepadSession session);
        /// <summary>メモリ上のEntryは、永続データを削除せずいつでも解放できます。</summary>
        protected override Result CanRemoveValue(NoteKey key, NoteEntry value) => Result.Success;
        /// <summary>Keyだけから、まだ内容を取得していないEntryを生成します。</summary>
        protected override Result<NoteEntry> CreateNewValue(NoteKey key) => new NoteEntry(key);

        /// <summary>保存ファイルからユーザーの一覧を作ります。個々の読み込み失敗は項目に保持します。</summary>
        public async Task<Result<NoteSummary[]>> ListAsync(NotepadSession session, CancellationToken token)
        {
            session.EnsureActive();
            token.ThrowIfCancellationRequested();
            var files = GetFiles(session);
            var listed = await files.GetAllIds();
            if (!listed.HasValue(out var keys)) return listed.Error!;
            var owned = keys.Where(key => key.User.Equals(session.User)).OrderBy(key => key.Id, StringComparer.Ordinal).ToArray();
            var summaries = new NoteSummary[owned.Length];
            for (var index = 0; index < owned.Length; index++)
            {
                token.ThrowIfCancellationRequested();
                var loaded = await files.Load(owned[index], new InvalidOperationException("No cached content."));
                Result<string> title = loaded.HasValue(out var content) ? content.Title : loaded.Error!;
                summaries[index] = new NoteSummary(owned[index], title);
            }
            token.ThrowIfCancellationRequested();
            return summaries;
        }

        /// <summary>明確な不在だけをfalseへ変換します。アクセス不能や対象種類の不一致は失敗のまま返します。</summary>
        public async Task<Result<bool>> ExistsAsync(NotepadSession session, NoteKey key, CancellationToken token)
        {
            session.EnsureAccess(key);
            token.ThrowIfCancellationRequested();
            var files = GetFiles(session);
            var exists = await files.Exists(key);
            if (exists.IsSuccess) return true;
            if (exists.Error!.InnerException is FileNotFoundException or DirectoryNotFoundException)
            {
                // 利用不能なドライブまで「不在」と扱わない。
                try { _ = File.GetAttributes(Path.GetPathRoot(files.GetCurrentRootPath())!); }
                catch (IOException error) { return error; }
                catch (UnauthorizedAccessException error) { return error; }
                return false;
            }
            return exists.Error;
        }

        /// <summary>読み込み成功後だけEntryの確定内容を更新します。</summary>
        public async Task<Result<NoteContent>> LoadAsync(NotepadSession session, NoteKey key, CancellationToken token)
        {
            session.EnsureAccess(key);
            token.ThrowIfCancellationRequested();
            var files = GetFiles(session);
            var acquired = GetOrCreate(key);
            if (!acquired.HasValue(out var entry)) return acquired.Error!;
            if (entry.IsDisposed) throw new ObjectDisposedException(nameof(NoteEntry));
            var loaded = await files.Load(key, new InvalidOperationException("Read persisted content."));
            token.ThrowIfCancellationRequested();
            if (loaded.HasValue(out var content)) entry.AcceptPersistedContent(content);
            return loaded;
        }

        /// <summary>未保存のIDに新規作成し、保存成功後だけ確定内容を反映します。</summary>
        public Task<Result> CreateAsync(NotepadSession session, NoteKey key, NoteContent content, CancellationToken token)
            => SaveAsync(session, key, content, create: true, token);

        /// <summary>既存の保存内容を更新します。不在を新規作成へ読み替えません。</summary>
        public Task<Result> UpdateAsync(NotepadSession session, NoteKey key, NoteContent content, CancellationToken token)
            => SaveAsync(session, key, content, create: false, token);

        private async Task<Result> SaveAsync(NotepadSession session, NoteKey key, NoteContent content, bool create, CancellationToken token)
        {
            if (content is null) throw new ArgumentNullException(nameof(content));
            var existence = await ExistsAsync(session, key, token);
            if (!existence.HasValue(out var exists)) return existence.Error!;
            if (exists == create) return new InvalidOperationException(create ? "That note already exists." : "That note no longer exists.");
            var acquired = GetOrCreate(key);
            if (!acquired.HasValue(out var entry)) return acquired.Error!;
            if (entry.IsDisposed) throw new ObjectDisposedException(nameof(NoteEntry));
            token.ThrowIfCancellationRequested();
            var files = GetFiles(session);
            var saved = await files.Save(key, content);
            // Saveはキャンセル不能なI/O。完了後の通知では成立済みの保存を取り消さない。
            if (saved.IsSuccess) entry.AcceptPersistedContent(content);
            return saved;
        }

        /// <summary>存在を確認して削除し、成功後にメモリのEntryを解除します。</summary>
        public async Task<Result> DeleteAsync(NotepadSession session, NoteKey key, CancellationToken token)
        {
            var existence = await ExistsAsync(session, key, token);
            if (!existence.HasValue(out var exists)) return existence.Error!;
            if (!exists) return new InvalidOperationException("That note no longer exists.");
            token.ThrowIfCancellationRequested();
            var files = GetFiles(session);
            var deleted = await files.Delete(key);
            if (deleted.IsSuccess && ContainsKey(key)) RemoveAndDispose(key).ThrowIfError();
            return deleted;
        }
    }
}
