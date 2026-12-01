using InteractionFlow.Samples.Notepad.Core.Entities;
using System;
using Xunit;

namespace InteractionFlow.Samples.Notepad.Tests
{
    public sealed class NotepadDataTests
    {
        [Fact]
        public void PublicAndNamedPublicAreDifferentAndIdsAreNormalized()
        {
            Assert.NotEqual(UserId.Public, new UserId(" public "));
            Assert.Equal(new UserId("ALICE"), new UserId(" alice "));
            Assert.Equal(new NoteKey(new UserId("alice"), "Shopping"), new NoteKey(new UserId("ALICE"), " shopping "));
        }

        [Theory]
        [InlineData("")]
        [InlineData("../note")]
        [InlineData("a/b")]
        [InlineData("日本語")]
        public void InvalidIdsCannotBecomeKeys(string id)
        {
            Assert.Throws<ArgumentException>(() => new UserId(id));
            Assert.Throws<ArgumentException>(() => new NoteKey(UserId.Public, id));
        }

        [Fact]
        public void ContentValidatesLimitsAndNormalizesNewlines()
        {
            Assert.Equal("a\nb\nc", new NoteContent("title", "a\r\nb\rc").Text);
            Assert.Throws<ArgumentException>(() => new NoteContent("a\nb", ""));
            Assert.Throws<ArgumentException>(() => new NoteContent(new string('x', 201), ""));
            Assert.Throws<ArgumentException>(() => new NoteContent("", new string('x', NoteContent.MaxTextLength + 1)));
        }

        [Fact]
        public void DraftKeepsOriginalOnEditsAndSaveFailureAndCanBeCancelled()
        {
            var original = new NoteContent("before", "body");
            var draft = new NoteDraft(new NoteKey(UserId.Public, "note"), original);
            draft.Apply(new NoteDraft.SetTitle("after"));
            Assert.Equal("before", original.Title);
            Assert.Throws<ArgumentException>(() => draft.Apply(new NoteDraft.SetTitle("bad\ntitle")));
            Assert.Equal("after", draft.Content.Title);
            draft.Apply(new NoteDraft.Save());
            Assert.Throws<InvalidOperationException>(() => draft.Apply(new NoteDraft.SetText("late")));
            draft.CompleteSave(false);
            Assert.Equal(DraftStatus.Editing, draft.Status);
            Assert.Equal("after", draft.Content.Title);
            draft.Apply(new NoteDraft.Cancel());
            Assert.Equal(DraftStatus.Cancelled, draft.Status);
            Assert.Throws<InvalidOperationException>(() => draft.Apply(new NoteDraft.Save()));
        }

        [Fact]
        public void StateOwnsSessionAndRejectsWorkAfterExit()
        {
            using var state = new NotepadState();
            var session = new NotepadSession(UserId.Public);
            state.BeginSession(session);
            Assert.Throws<ArgumentException>(() => session.EnsureAccess(new NoteKey(new UserId("public"), "note")));
            state.SelectAction(NotepadAction.Exit);
            Assert.Throws<InvalidOperationException>(() => state.RequireSession());
            state.EndSession();
            Assert.True(session.IsEnded);
            Assert.Null(state.Session);
            Assert.Throws<ObjectDisposedException>(() => session.EnsureActive());
            using var another = new NotepadSession(UserId.Public);
            Assert.Throws<InvalidOperationException>(() => state.BeginSession(another));
        }

        [Fact]
        public void EntryIsGeneratedWithoutContentAndDisposalDoesNotRetainIt()
        {
            var entry = new NoteEntry(new NoteKey(UserId.Public, "note"));
            Assert.Null(entry.Content);
            entry.AcceptPersistedContent(new("title", "text"));
            entry.Dispose();
            Assert.Null(entry.Content);
            Assert.Throws<ObjectDisposedException>(() => entry.AcceptPersistedContent(new("", "")));
        }
    }
}
