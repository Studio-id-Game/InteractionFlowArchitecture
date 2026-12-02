using InteractionFlow.Core.Entities.Architectures;
using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Core.Interactions;
using InteractionFlow.Samples.Notepad.Core.SystemFlows;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Tests
{
    internal sealed class NotepadTestEnvironment
    {
        public NotepadState State { get; } = new();
        public Input Operation { get; } = new();
        public Output Reaction { get; } = new();
        public Notes Storage { get; } = new();
        public Errors Exception { get; } = new();
        public Cancellation Cancel { get; } = new();

        public NotepadApplication CreateApplication() => new(
            new StartSession(Operation, Reaction, Exception, Cancel),
            new SelectAction(Operation, Reaction, Exception, Cancel),
            new ListNotes(Storage, Operation, Reaction, Exception, Cancel),
            new EditNote(Storage, Operation, Reaction, Exception, Cancel),
            new DeleteNote(Storage, Operation, Reaction, Exception, Cancel),
            new EndSession(Storage, Reaction, Exception, Cancel));

        public sealed class Input : Operation, ISessionOperation, IMenuOperation, INoteOperation
        {
            public Queue<SessionRequest> Requests { get; } = new();
            public Queue<NotepadAction> Actions { get; } = new();
            public Queue<NoteSelection> Selections { get; } = new();
            public Queue<NoteDraft.EditCommand> Commands { get; } = new();
            public InputIntent Confirmation { get; set; } = InputIntent.Submit;
            public InputIntent Dismissal { get; set; } = InputIntent.Submit;
            public int Reads { get; private set; }
            public int EditReads { get; private set; }
            public int MenuReads { get; private set; }
            public Action? BeforeSessionRead { get; set; }
            public Func<Task>? BeforeEditRead { get; set; }
            public override void ForceResetMemoryState() { }
            public ValueTask<SessionRequest> ReadSessionRequestAsync(CancellationToken token)
            {
                Reads++;
                BeforeSessionRead?.Invoke();
                return new(Requests.Dequeue());
            }
            public ValueTask<NotepadAction> ReadActionAsync(NotepadSession session, CancellationToken token)
            {
                Reads++;
                MenuReads++;
                return new(Actions.Count == 0 ? NotepadAction.Exit : Actions.Dequeue());
            }
            public ValueTask<NoteSelection> ReadNewNoteAsync(NotepadSession session, CancellationToken token)
            {
                Reads++;
                return new(Selections.Dequeue());
            }
            public ValueTask<NoteSelection> ReadExistingNoteAsync(NotepadSession session, IReadOnlyList<NoteSummary> notes, CancellationToken token)
            {
                Reads++;
                return new(Selections.Dequeue());
            }
            public async ValueTask<NoteDraft.EditCommand> ReadEditCommandAsync(NoteDraft draft, CancellationToken token)
            {
                Reads++;
                EditReads++;
                if (BeforeEditRead != null) await BeforeEditRead();
                return Commands.Dequeue();
            }
            public ValueTask<InputIntent> ReadDeleteConfirmationAsync(NoteKey key, CancellationToken token)
            {
                Reads++;
                return new(Confirmation);
            }
            public List<IReadOnlyList<NoteSummary>> DismissedLists { get; } = new();
            public ValueTask<InputIntent> ReadListDismissalAsync(IReadOnlyList<NoteSummary> notes, CancellationToken token)
            {
                Reads++;
                DismissedLists.Add(notes);
                return new(Dismissal);
            }
        }

        public sealed class Output : Reaction, ISessionReaction, IMenuReaction, INoteReaction
        {
            public string? FailAt { get; set; }
            public Exception Failure { get; set; } = new InvalidOperationException("presentation");
            public List<string> Calls { get; } = new();
            public List<NotepadSession> Sessions { get; } = new();
            public List<NoteDraft> Drafts { get; } = new();
            public List<Result> SaveResults { get; } = new();
            public List<Result> Failures { get; } = new();
            public List<NoteSummary[]> Lists { get; } = new();
            public Func<UserId, NotepadSession> SessionFactory { get; set; } = user => new(user);
            public int RejectedLogins { get; set; }
            public override void ForceResetMemoryState() { }
            private ValueTask<ReactionEnd> Present(string name)
            {
                Calls.Add(name);
                return new(GetEnd(FailAt == name ? Failure : null));
            }
            public ValueTask<ReactionEnd> ShowSessionPromptAsync(CancellationToken token) => Present("session-prompt");
            public ValueTask<ReactionEnd> ApplySessionRequestAndShowResultAsync(NotepadState state, SessionRequest request, CancellationToken token)
            {
                if (request.Intent == InputIntent.Exit) state.RequestExit();
                else if (request.Intent == InputIntent.Submit)
                {
                    if (RejectedLogins > 0) RejectedLogins--;
                    else
                    {
                        var session = SessionFactory(request.User!);
                        state.BeginSession(session);
                        Sessions.Add(session);
                    }
                }
                return Present("session-result");
            }
            public ValueTask<ReactionEnd> ShowSessionEndedAsync(CancellationToken token) => Present("session-ended");
            public ValueTask<ReactionEnd> ShowMenuAsync(NotepadSession session, CancellationToken token) => Present("menu");
            public ValueTask<ReactionEnd> ApplyActionAndShowResultAsync(NotepadState state, NotepadAction action, CancellationToken token)
            {
                state.SelectAction(action);
                return Present("action");
            }
            public ValueTask<ReactionEnd> ShowNotesAsync(Result<NoteSummary[]> notes, CancellationToken token)
            {
                if (notes.HasValue(out var list)) Lists.Add(list);
                return Present("list");
            }
            public ValueTask<ReactionEnd> ShowNewNotePromptAsync(CancellationToken token) => Present("new-note");
            public ValueTask<ReactionEnd> ShowDraftAsync(NoteDraft draft, CancellationToken token)
            {
                Drafts.Add(draft);
                return Present("draft");
            }
            public ValueTask<ReactionEnd> ApplyEditCommandAndShowResultAsync(NoteDraft draft, NoteDraft.EditCommand command, CancellationToken token)
            {
                draft.Apply(command);
                return Present("edit");
            }
            public ValueTask<ReactionEnd> ApplySaveResultAndShowResultAsync(NoteDraft draft, Result result, CancellationToken token)
            {
                SaveResults.Add(result);
                draft.CompleteSave(result.IsSuccess);
                return Present("save-result");
            }
            public ValueTask<ReactionEnd> ShowDeleteConfirmationAsync(NoteKey key, CancellationToken token) => Present("delete-confirmation");
            public ValueTask<ReactionEnd> ShowDeleteResultAsync(NoteKey key, Result result, CancellationToken token) => Present("delete-result");
            public ValueTask<ReactionEnd> ShowFailureAsync(Result failure, CancellationToken token)
            {
                Failures.Add(failure);
                return Present("failure");
            }
            public ValueTask<ReactionEnd> ApplyIntentAndShowResultAsync(NotepadState state, InputIntent intent, CancellationToken token)
            {
                if (intent == InputIntent.Exit) state.RequestExit();
                return Present("intent");
            }
        }

        public sealed class Notes : Storage<NoteKey, PersistentEntry<NoteKey, NoteContent>>, INoteStorage
        {
            // 永続データの代役。解放しても保存内容は残す。
            public Dictionary<NoteKey, NoteContent> Saved { get; } = new();
            public List<PersistentEntry<NoteKey, NoteContent>> Entries { get; } = new();
            private readonly SavedNotes files;
            public Notes() => files = new(this);
            public List<UserId> ListedUsers { get; } = new();
            public int Writes { get; private set; }
            public int Deletes { get; private set; }
            public int FailSaves { get; set; }
            public Exception? LoadFailure { get; set; }
            public Exception? ListFailure { get; set; }
            public Exception? ClearFailure { get; set; }
            protected override Result CanRemoveValue(NoteKey key, PersistentEntry<NoteKey, NoteContent> value)
                => ClearFailure is null ? Result.Success : ClearFailure;
            protected override Result<PersistentEntry<NoteKey, NoteContent>> CreateNewValue(NoteKey key)
            {
                var entry = new PersistentEntry<NoteKey, NoteContent>(key, null);
                Entries.Add(entry);
                return entry;
            }
            public Task<Result<NoteSummary[]>> ListAsync(NotepadSession session, CancellationToken token)
            {
                session.EnsureActive();
                ListedUsers.Add(session.User);
                Result<NoteSummary[]> result = ListFailure != null ? ListFailure : Saved
                    .Where(pair => pair.Key.User.Equals(session.User))
                    .Select(pair => new NoteSummary(pair.Key, pair.Value.Title)).ToArray();
                return Task.FromResult(result);
            }
            public Task<Result<bool>> ExistsAsync(NotepadSession session, NoteKey key, CancellationToken token)
            {
                session.EnsureAccess(key);
                return Task.FromResult<Result<bool>>(Saved.ContainsKey(key));
            }
            public async Task<Result<NoteContent>> LoadAsync(NotepadSession session, NoteKey key, CancellationToken token)
            {
                session.EnsureAccess(key);
                var acquired = GetOrCreate(key);
                if (!acquired.HasValue(out var entry)) return acquired.Error!;
                if (entry.Value is { } cached) return cached;
                return await entry.Load(files);
            }
            public Task<Result> CreateAsync(NotepadSession session, NoteKey key, NoteContent content, CancellationToken token)
                => Write(session, key, content, create: true);
            public Task<Result> UpdateAsync(NotepadSession session, NoteKey key, NoteContent content, CancellationToken token)
                => Write(session, key, content, create: false);
            private Task<Result> Write(NotepadSession session, NoteKey key, NoteContent content, bool create)
            {
                session.EnsureAccess(key);
                Writes++;
                if (FailSaves-- > 0) return Task.FromResult<Result>(new InvalidOperationException("save failed"));
                if (Saved.ContainsKey(key) == create) return Task.FromResult<Result>(new InvalidOperationException("existence mismatch"));
                var acquired = GetOrCreate(key);
                if (!acquired.HasValue(out var entry)) return Task.FromResult<Result>(acquired.Error!);
                return entry.SaveAndUpdate(files, content);
            }
            public Task<Result> DeleteAsync(NotepadSession session, NoteKey key, CancellationToken token)
            {
                session.EnsureAccess(key);
                Deletes++;
                if (!Saved.Remove(key)) return Task.FromResult<Result>(new InvalidOperationException("missing"));
                if (ContainsKey(key)) RemoveAndDispose(key).ThrowIfError();
                return Task.FromResult(Result.Success);
            }
        }

        private sealed class SavedNotes(Notes owner) : IPersistencePort<NoteKey, NoteContent>
        {
            public ReadOnlyMemory<IDependencyNode> Dependency => ReadOnlyMemory<IDependencyNode>.Empty;
            public Task<Result<NoteContent>> Load(NoteKey key, Result<NoteContent> oldValue)
            {
                if (owner.LoadFailure != null) return Task.FromResult<Result<NoteContent>>(owner.LoadFailure);
                return Task.FromResult<Result<NoteContent>>(owner.Saved.TryGetValue(key, out var content)
                    ? content : new InvalidOperationException("Missing"));
            }
            public Task<Result> Save(NoteKey key, Result<NoteContent> value)
            {
                if (!value.HasValue(out var content)) return Task.FromResult<Result>(value.Error!);
                owner.Saved[key] = content;
                return Task.FromResult(Result.Success);
            }
            public Task<Result> Delete(NoteKey key) => throw new NotSupportedException();
            public Task<Result> Exists(NoteKey key) => throw new NotSupportedException();
            public Task<Result<NoteKey[]>> GetAllIds() => throw new NotSupportedException();
        }

        public sealed class Errors : ExceptionHandling
        {
            public override void ForceResetMemoryState() { }
            protected override ValueTask<ReactionEnd> HandleExceptionCoreAsync(IFlowContext context, Exception exception)
                => new(GetEnd(exception));
        }
        public sealed class Cancellation : CancellationHandling
        {
            public override void ForceResetMemoryState() { }
            protected override ValueTask<ReactionEnd> AfterCancellationCoreAsync(IFlowContext context,
                OperationCanceledException exception, Result waitAndResetResult) => new(GetEnd(waitAndResetResult));
        }
    }
}
