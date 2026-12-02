using InteractionFlow.Core.Entities.Architectures;
using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ExternalPorts;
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
    /// <summary>保存済みノートとセッション中の確定内容のキャッシュを管理します。操作は逐次実行します。</summary>
    public abstract class FileNoteStorageBase(params IDependencyNode[] dependency)
        : Storage<NoteKey, PersistentEntry<NoteKey, NoteContent>>(null, dependency), INoteStorage
    {
        /// <summary>キャッシュは永続データを削除せずいつでも解放できます。</summary>
        protected override Result CanRemoveValue(NoteKey key, PersistentEntry<NoteKey, NoteContent> value) => Result.Success;
        /// <summary>Keyから未取得のEntryを生成します。保存済みノートの作成や読み込みは行いません。</summary>
        protected override Result<PersistentEntry<NoteKey, NoteContent>> CreateNewValue(NoteKey key)
            => new PersistentEntry<NoteKey, NoteContent>(key, null);

        /// <summary>有効なセッションに対応する永続化実装を取得します。派生型はセッションの種類も検証します。</summary>
        protected abstract FilePersistence<NoteKey, NoteContent> GetFiles(NotepadSession session);

        /// <summary>保存済みのIDと、取得済みならキャッシュされた内容から一覧を作ります。個々の読み込み失敗は項目に保持します。</summary>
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
                var loaded = await LoadCachedAsync(files, owned[index], token);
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

        /// <summary>取得済みの内容を返します。未取得の場合は保存内容を読み込んでキャッシュします。</summary>
        public async Task<Result<NoteContent>> LoadAsync(NotepadSession session, NoteKey key, CancellationToken token)
        {
            session.EnsureAccess(key);
            token.ThrowIfCancellationRequested();
            var files = GetFiles(session);
            return await LoadCachedAsync(files, key, token);
        }

        private async Task<Result<NoteContent>> LoadCachedAsync(FilePersistence<NoteKey, NoteContent> files,
            NoteKey key, CancellationToken token)
        {
            var acquired = GetOrCreate(key);
            if (!acquired.HasValue(out var entry)) return acquired.Error!;
            if (entry.Value is { } cached) return cached;
            var loaded = await entry.Load(files);
            token.ThrowIfCancellationRequested();
            return loaded;
        }

        /// <summary>未保存のIDに新規作成します。</summary>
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
            token.ThrowIfCancellationRequested();
            var files = GetFiles(session);
            var acquired = GetOrCreate(key);
            if (!acquired.HasValue(out var entry)) return acquired.Error!;
            var saved = await entry.SaveAndUpdate(files, content);
            // Saveはキャンセル不能なI/O。完了後の通知では成立済みの保存を取り消さない。
            return saved;
        }

        /// <summary>永続データの削除成功後にキャッシュを解除・破棄します。</summary>
        public async Task<Result> DeleteAsync(NotepadSession session, NoteKey key, CancellationToken token)
        {
            var existence = await ExistsAsync(session, key, token);
            if (!existence.HasValue(out var exists)) return existence.Error!;
            if (!exists) return new InvalidOperationException("That note no longer exists.");
            token.ThrowIfCancellationRequested();
            var files = GetFiles(session);
            var acquired = GetOrCreate(key);
            if (!acquired.HasValue(out var entry)) return acquired.Error!;
            var deleted = await entry.DeleteAndReset(files);
            if (deleted.IsSuccess) RemoveAndDispose(key).ThrowIfError();
            return deleted;
        }
    }
}
