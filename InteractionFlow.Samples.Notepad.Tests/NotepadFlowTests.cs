using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.Interactions;
using System;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.Notepad.Tests
{
    public sealed class NotepadFlowTests
    {
        private static readonly UserId Alice = new("alice");
        private static readonly NoteKey Key = new(Alice, "note");
        private static NotepadTestEnvironment Create()
        {
            var env = new NotepadTestEnvironment();
            env.Operation.Requests.Enqueue(new(InputIntent.Submit, Alice));
            return env;
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task CreateEditListDeleteUseTheSameFlowWithExtendedSessionData(bool extended)
        {
            var env = Create();
            var request = extended ? new CredentialRequest(Alice) : env.Operation.Requests.Dequeue();
            env.Operation.Requests.Clear();
            env.Operation.Requests.Enqueue(request);
            if (extended) env.Reaction.SessionFactory = user => new KeySession(user);
            foreach (var action in new[] { NotepadAction.Create, NotepadAction.Edit, NotepadAction.List, NotepadAction.Delete })
                env.Operation.Actions.Enqueue(action);
            for (var i = 0; i < 3; i++) env.Operation.Selections.Enqueue(new(InputIntent.Submit, Key));
            env.Operation.Commands.Enqueue(new NoteDraft.SetTitle("日本語"));
            env.Operation.Commands.Enqueue(new NoteDraft.SetText("本文\nsecond"));
            env.Operation.Commands.Enqueue(new NoteDraft.Save());
            env.Operation.Commands.Enqueue(new NoteDraft.SetText("edited"));
            env.Operation.Commands.Enqueue(new NoteDraft.Save());
            using var context = new FlowContext().With(env.State);

            var end = await env.CreateApplication().ExecuteAsync(context);

            Assert.False(end.HasException, end.Exception?.ToString());
            Assert.True(request.IsDisposed);
            Assert.Equal(2, env.Storage.Writes);
            Assert.Equal(1, env.Storage.Deletes);
            Assert.Empty(env.Storage.Saved);
            Assert.Equal("本文\nsecond", env.Reaction.Drafts[0].Content.Text);
            Assert.Equal("edited", env.Reaction.Drafts[1].Content.Text);
            Assert.Same(env.Reaction.Lists[1], Assert.Single(env.Operation.DismissedLists));
            Assert.All(env.Reaction.Drafts, draft => Assert.Equal(DraftStatus.Saved, draft.Status));
            Assert.All(env.Storage.Entries, entry => Assert.Null(entry.Value));
            Assert.Empty(env.Storage);
            Assert.Null(env.State.Session);
            var session = Assert.Single(env.Reaction.Sessions);
            Assert.True(session.IsEnded);
            if (extended)
            {
                Assert.True(((CredentialRequest)request).Cleared);
                Assert.True(((KeySession)session).Cleared);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task SaveFailureKeepsTheSameDraftForRetry(bool existing)
        {
            var env = Create();
            var original = new NoteContent("original", "kept");
            if (existing) env.Storage.Saved.Add(Key, original);
            env.Storage.FailSaves = 1;
            env.Operation.Actions.Enqueue(existing ? NotepadAction.Edit : NotepadAction.Create);
            env.Operation.Selections.Enqueue(new(InputIntent.Submit, Key));
            env.Operation.Commands.Enqueue(new NoteDraft.SetTitle("candidate"));
            env.Operation.Commands.Enqueue(new NoteDraft.Save());
            env.Operation.Commands.Enqueue(new NoteDraft.Save());
            using var context = new FlowContext().With(env.State);

            var end = await env.CreateApplication().ExecuteAsync(context);

            Assert.False(end.HasException, end.Exception?.ToString());
            Assert.Equal(2, env.Storage.Writes);
            Assert.Single(env.Reaction.Drafts);
            Assert.False(env.Reaction.SaveResults[0].IsSuccess);
            Assert.True(env.Reaction.SaveResults[1].IsSuccess);
            Assert.Equal("candidate", env.Storage.Saved[Key].Title);
            Assert.Equal("original", original.Title);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task CancellationOfDraftNeverSavesOrChangesOriginal(bool failSaveFirst)
        {
            var env = Create();
            var original = new NoteContent("original", "kept");
            env.Storage.Saved.Add(Key, original);
            env.Storage.FailSaves = failSaveFirst ? 1 : 0;
            env.Operation.Actions.Enqueue(NotepadAction.Edit);
            env.Operation.Selections.Enqueue(new(InputIntent.Submit, Key));
            env.Operation.Commands.Enqueue(new NoteDraft.SetTitle("changed"));
            if (failSaveFirst) env.Operation.Commands.Enqueue(new NoteDraft.Save());
            env.Operation.Commands.Enqueue(new NoteDraft.Cancel());
            using var context = new FlowContext().With(env.State);

            var end = await env.CreateApplication().ExecuteAsync(context);

            Assert.False(end.HasException);
            Assert.Same(original, env.Storage.Saved[Key]);
            Assert.Equal(failSaveFirst ? 1 : 0, env.Storage.Writes);
        }

        [Fact]
        public async Task DuplicateCreateAndUnreadableEditNeverReachTheEditor()
        {
            var env = Create();
            var original = new NoteContent("original", "kept");
            env.Storage.Saved.Add(Key, original);
            env.Storage.LoadFailure = new InvalidOperationException("unreadable");
            env.Operation.Actions.Enqueue(NotepadAction.Create);
            env.Operation.Actions.Enqueue(NotepadAction.Edit);
            env.Operation.Selections.Enqueue(new(InputIntent.Submit, Key));
            env.Operation.Selections.Enqueue(new(InputIntent.Submit, Key));
            using var context = new FlowContext().With(env.State);

            var end = await env.CreateApplication().ExecuteAsync(context);

            Assert.False(end.HasException);
            Assert.Equal(2, env.Reaction.Failures.Count);
            Assert.Equal(0, env.Operation.EditReads);
            Assert.Equal(0, env.Storage.Writes);
            Assert.Same(original, env.Storage.Saved[Key]);
        }

        [Theory]
        [InlineData("session-prompt", 0)]
        [InlineData("menu", 1)]
        [InlineData("new-note", 2)]
        [InlineData("draft", 3)]
        [InlineData("edit", 4)]
        public async Task PresentationFailureStopsBeforeTheNextInputOrSave(string failAt, int expectedReads)
        {
            var env = Create();
            env.Reaction.FailAt = failAt;
            env.Operation.Actions.Enqueue(NotepadAction.Create);
            env.Operation.Selections.Enqueue(new(InputIntent.Submit, Key));
            env.Operation.Commands.Enqueue(new NoteDraft.Save());
            using var context = new FlowContext().With(env.State);

            var end = await env.CreateApplication().ExecuteAsync(context);

            Assert.Same(env.Reaction.Failure, end.Exception);
            Assert.Equal(expectedReads, env.Operation.Reads);
            Assert.Equal(0, env.Storage.Writes);
            Assert.Null(env.State.Session);
        }

        [Fact]
        public async Task SaveRemainsCommittedIfItsResultCannotBePresented()
        {
            var env = Create();
            env.Reaction.FailAt = "save-result";
            env.Operation.Actions.Enqueue(NotepadAction.Create);
            env.Operation.Selections.Enqueue(new(InputIntent.Submit, Key));
            env.Operation.Commands.Enqueue(new NoteDraft.SetText("saved"));
            env.Operation.Commands.Enqueue(new NoteDraft.Save());
            using var context = new FlowContext().With(env.State);

            var end = await env.CreateApplication().ExecuteAsync(context);

            Assert.Same(env.Reaction.Failure, end.Exception);
            Assert.Equal("saved", env.Storage.Saved[Key].Text);
            Assert.Equal(1, env.Operation.MenuReads);
        }

        [Theory]
        [InlineData(InputIntent.Cancel)]
        [InlineData(InputIntent.Exit)]
        public async Task DeleteRequiresExplicitConfirmation(InputIntent intent)
        {
            var env = Create();
            env.Storage.Saved.Add(Key, new("title", "text"));
            env.Operation.Actions.Enqueue(NotepadAction.Delete);
            env.Operation.Selections.Enqueue(new(InputIntent.Submit, Key));
            env.Operation.Confirmation = intent;
            using var context = new FlowContext().With(env.State);

            var end = await env.CreateApplication().ExecuteAsync(context);

            Assert.False(end.HasException);
            Assert.Equal(0, env.Storage.Deletes);
            Assert.Single(env.Storage.Saved);
            Assert.Equal(intent == InputIntent.Exit ? 1 : 2, env.Operation.MenuReads);
        }

        [Fact]
        public async Task SwitchingUsersClearsStorageAndReleasesKeysBeforeReadingTheNextLogin()
        {
            var env = Create();
            var bob = new UserId("bob");
            var bobKey = new NoteKey(bob, "note");
            env.Storage.Saved.Add(Key, new("alice", "private"));
            env.Storage.Saved.Add(bobKey, new("bob", "private"));
            env.Reaction.SessionFactory = user => new KeySession(user);
            env.Operation.Requests.Enqueue(new(InputIntent.Submit, bob));
            env.Operation.Actions.Enqueue(NotepadAction.Edit);
            env.Operation.Actions.Enqueue(NotepadAction.SwitchUser);
            env.Operation.Actions.Enqueue(NotepadAction.List);
            env.Operation.Selections.Enqueue(new(InputIntent.Submit, Key));
            env.Operation.Commands.Enqueue(new NoteDraft.Cancel());
            env.Operation.BeforeSessionRead = () =>
            {
                if (env.Reaction.Sessions.Count == 0) return;
                Assert.True(((KeySession)env.Reaction.Sessions[0]).Cleared);
                Assert.All(env.Storage.Entries, entry => Assert.Null(entry.Value));
                Assert.Empty(env.Storage);
            };
            using var context = new FlowContext().With(env.State);

            var end = await env.CreateApplication().ExecuteAsync(context);

            Assert.False(end.HasException);
            Assert.Equal(new[] { Alice, bob }, env.Storage.ListedUsers);
            Assert.All(env.Reaction.Lists[0], summary => Assert.Equal(Alice, summary.Key.User));
            Assert.All(env.Reaction.Lists[1], summary => Assert.Equal(bob, summary.Key.User));
            Assert.All(env.Reaction.Sessions, session => Assert.True(session.IsEnded));
            Assert.Equal(2, env.Storage.Saved.Count);
        }

        [Fact]
        public async Task FailedLoginAndCancelledLoginDoNotOpenTheMenu()
        {
            var env = Create();
            env.Reaction.RejectedLogins = 1;
            env.Operation.Requests.Enqueue(new(InputIntent.Cancel));
            env.Operation.Requests.Enqueue(new(InputIntent.Exit));
            var requests = env.Operation.Requests.ToArray();
            using var context = new FlowContext().With(env.State);

            var end = await env.CreateApplication().ExecuteAsync(context);

            Assert.False(end.HasException);
            Assert.Equal(0, env.Operation.MenuReads);
            Assert.Empty(env.Reaction.Sessions);
            Assert.All(requests, request => Assert.True(request.IsDisposed));
        }

        [Fact]
        public async Task CleanupAttemptsSessionReleaseWhenStorageClearFailsAndKeepsTheEarlierFailure()
        {
            var env = Create();
            env.Storage.Saved.Add(Key, new("title", "text"));
            env.Storage.ClearFailure = new InvalidOperationException("storage-clear");
            env.Reaction.FailAt = "edit";
            env.Operation.Actions.Enqueue(NotepadAction.Edit);
            env.Operation.Selections.Enqueue(new(InputIntent.Submit, Key));
            env.Operation.Commands.Enqueue(new NoteDraft.Cancel());
            env.Reaction.SessionFactory = user => new KeySession(user) { ThrowOnDispose = true };
            using var context = new FlowContext().With(env.State);

            var end = await env.CreateApplication().ExecuteAsync(context);

            Assert.Same(env.Reaction.Failure, end.Exception);
            Assert.True(((KeySession)Assert.Single(env.Reaction.Sessions)).Cleared);
            Assert.Null(env.State.Session);
        }

        [Fact]
        public async Task CleanupFailureIsReportedWhenThereWasNoEarlierFailure()
        {
            var env = Create();
            env.Storage.GetOrCreate(Key).ThrowIfError();
            env.Storage.ClearFailure = new InvalidOperationException("storage-clear");
            using var context = new FlowContext().With(env.State);

            var end = await env.CreateApplication().ExecuteAsync(context);

            Assert.Same(env.Storage.ClearFailure, Assert.Single(Assert.IsType<AggregateException>(end.Exception).InnerExceptions));
            Assert.True(Assert.Single(env.Reaction.Sessions).IsEnded);
        }

        [Fact]
        public async Task ThrownExceptionKeepsItsIdentityAndStillClosesTheSession()
        {
            var env = Create();
            env.Exception.ThrowException = true;
            env.Operation.Actions.Enqueue(NotepadAction.Create);
            env.Operation.Selections.Enqueue(new(InputIntent.Submit, Key));
            var failure = new InvalidOperationException("read");
            env.Operation.BeforeEditRead = () => Task.FromException(failure);
            env.Reaction.SessionFactory = user => new KeySession(user) { ThrowOnDispose = true };
            using var context = new FlowContext().With(env.State);

            var caught = await Assert.ThrowsAsync<InvalidOperationException>(() => env.CreateApplication().ExecuteAsync(context));

            Assert.Same(failure, caught);
            Assert.True(((KeySession)Assert.Single(env.Reaction.Sessions)).Cleared);
            Assert.Null(env.State.Session);
        }

        [Fact]
        public async Task AsyncEditCancellationReturnsToMenuWithoutSaving()
        {
            var env = Create();
            env.Operation.Actions.Enqueue(NotepadAction.Create);
            env.Operation.Selections.Enqueue(new(InputIntent.Submit, Key));
            using var context = new FlowContext().With(env.State);
            env.Operation.BeforeEditRead = async () =>
            {
                await Task.Yield();
                context.Cancellation.Cancel();
                context.Cancellation.GetToken().ThrowIfCancellationRequested();
            };

            var end = await env.CreateApplication().ExecuteAsync(context);

            Assert.False(end.HasException, end.Exception?.ToString());
            Assert.Equal(2, env.Operation.MenuReads);
            Assert.Equal(0, env.Storage.Writes);
            Assert.True(Assert.Single(env.Reaction.Sessions).IsEnded);
        }

        [Fact]
        public async Task EditingWithoutLoginDoesNotAccessStorageOrReadInput()
        {
            var env = new NotepadTestEnvironment();
            using var context = new FlowContext().With(env.State);
            var edit = new EditNote(env.Storage, env.Operation, env.Reaction, env.Exception, env.Cancel);

            var end = await edit.ExecuteAsync(context);

            Assert.True(end.HasException);
            Assert.Empty(env.Storage.ListedUsers);
            Assert.Equal(0, env.Operation.Reads);
        }

        [Theory]
        [InlineData(NotepadAction.Edit)]
        [InlineData(NotepadAction.Delete)]
        public async Task UnlistedSelectionStopsBeforeEditingOrDeleteConfirmation(NotepadAction action)
        {
            var env = Create();
            env.Storage.Saved.Add(Key, new("title", "body"));
            env.Operation.Actions.Enqueue(action);
            env.Operation.Selections.Enqueue(new(InputIntent.Submit, new NoteKey(Alice, "other")));
            using var context = new FlowContext().With(env.State);

            var end = await env.CreateApplication().ExecuteAsync(context);

            Assert.IsType<ArgumentException>(end.Exception);
            Assert.Empty(env.Reaction.Drafts);
            Assert.DoesNotContain("delete-confirmation", env.Reaction.Calls);
            Assert.Equal(0, env.Storage.Writes);
            Assert.Equal(0, env.Storage.Deletes);
            Assert.Equal("body", env.Storage.Saved[Key].Text);
        }

        private sealed class CredentialRequest(UserId user) : SessionRequest(InputIntent.Submit, user)
        {
            public bool Cleared { get; private set; }
            protected override void DisposeCore() => Cleared = true;
        }
        private sealed class KeySession(UserId user) : NotepadSession(user)
        {
            public bool Cleared { get; private set; }
            public bool ThrowOnDispose { get; init; }
            protected override void DisposeCore()
            {
                Cleared = true;
                if (ThrowOnDispose) throw new InvalidOperationException("key-release");
            }
        }
    }
}
