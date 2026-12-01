using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.Externals;
using InteractionFlow.Standard.ConsoleSystem.Entities;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.Parrot.Tests
{
    public sealed class ConsoleConnectionTests
    {
        [Theory]
        [InlineData("0", 0)]
        [InlineData("  PARROTAUTO  ", 1)]
        [InlineData("3", 3)]
        [InlineData("parrotcustomgreeting", 4)]
        public async Task MenuAcceptsIndicesAndNames(string text, int index)
        {
            var input = new LineInput(text);
            var choice = await new ConsoleParrotOperation(input).ReadMenuChoiceAsync(ConversationPresets.All,
                TestContext.Current.CancellationToken);
            Assert.Same(ConversationPresets.All[index], Assert.IsType<ParrotMenu.Start>(choice).Preset);
        }

        [Theory]
        [InlineData("5")]
        [InlineData(" repeatlast ")]
        public async Task RepeatLastIsAChoiceRatherThanAPreset(string text)
        {
            var choice = await new ConsoleParrotOperation(new LineInput(text)).ReadMenuChoiceAsync(
                ConversationPresets.All, TestContext.Current.CancellationToken);
            Assert.IsType<ParrotMenu.RepeatLast>(choice);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task EmptyMenuInputAndEofRequestExit(string? text)
        {
            var choice = await new ConsoleParrotOperation(new LineInput(text)).ReadMenuChoiceAsync(
                ConversationPresets.All, TestContext.Current.CancellationToken);
            Assert.IsType<ParrotMenu.Exit>(choice);
        }

        [Theory]
        [InlineData("-1")]
        [InlineData("6")]
        [InlineData("unknown")]
        public async Task InvalidMenuInputRemainsAnUnknownChoice(string text)
        {
            var choice = await new ConsoleParrotOperation(new LineInput(text)).ReadMenuChoiceAsync(
                ConversationPresets.All, TestContext.Current.CancellationToken);
            Assert.IsType<ParrotMenu.Unknown>(choice);
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData("", null)]
        [InlineData("   ", null)]
        [InlineData(" hello ", " hello ")]
        public async Task ManualConversationInputPreservesWordsAndMapsBlankOrEofToFinish(string? text, string? expected)
        {
            var value = await new ConsoleParrotOperation(new LineInput(text)).ReadConversationInputAsync(
                ConversationInputSource.Manual, TestContext.Current.CancellationToken);
            Assert.Equal(expected, value.Text);
        }

        [Fact]
        public async Task InputCancellationReachesStandardInputAndWaitsForItsCompletion()
        {
            var input = new LineInput(null) { Block = true };
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            var task = new ConsoleParrotOperation(input).ReadConversationInputAsync(ConversationInputSource.Manual, cancellation.Token).AsTask();
            await input.Started.Task.WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
            Assert.True(input.Finished);
        }

        [Fact]
        public async Task AutomaticInputCanBeCanceledWithoutReadingTheConsole()
        {
            var input = new LineInput(null);
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            var task = new ConsoleParrotOperation(input).ReadConversationInputAsync(ConversationInputSource.Automatic, cancellation.Token).AsTask();
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
            Assert.Equal(0, input.Reads);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task MenuOutputKeepsItsConnectionContextAliveUntilCompletion(bool selecting)
        {
            var output = new Output { Defer = true };
            var reaction = new ConsoleParrotReaction(output);
            var menu = new ParrotMenu(ConversationPresets.All);
            var end = selecting
                ? await reaction.ApplyMenuChoiceAndShowResultAsync(menu, new ParrotMenu.Unknown(), TestContext.Current.CancellationToken)
                : await reaction.ShowMenuAsync(menu, TestContext.Current.CancellationToken);
            Assert.False(end.HasException, end.Exception?.ToString());
            Assert.Single(output.Writes);
        }

        [Fact]
        public async Task ColorfulMessagesUseCyanAndFinishingDoesNotPromptForMoreInput()
        {
            var output = new Output();
            var reaction = new ConsoleParrotReaction(output);
            var conversation = new Conversation(ConversationPresets.Colorful);
            var end = await reaction.ShowConversationGreetingAsync(conversation.Greeting, TestContext.Current.CancellationToken);
            Assert.False(end.HasException);
            Assert.Equal(ConsoleColor.Cyan, output.Writes[0].Style.Foreground);
            Assert.Null(output.Writes[1].Style.Foreground);
            output.Writes.Clear();
            end = await reaction.ApplyConversationInputAndShowResponseAsync(conversation, new(null), TestContext.Current.CancellationToken);
            Assert.False(end.HasException);
            Assert.True(conversation.IsFinished);
            Assert.Single(output.Writes);
            Assert.Equal(ConsoleColor.Cyan, output.Writes[0].Style.Foreground);
        }

        [Fact]
        public async Task AutomaticEchoFailureStopsBeforeTheParrotReply()
        {
            var failure = new InvalidOperationException("output");
            var output = new Output { Failure = failure };
            var end = await new ConsoleParrotReaction(output).ApplyConversationInputAndShowResponseAsync(
                new Conversation(ConversationPresets.Automatic), new("hello"), TestContext.Current.CancellationToken);
            Assert.Same(failure, end.Exception);
            Assert.Equal("hello", Assert.Single(output.Writes).Text);
        }

        [Fact]
        public async Task CancellationDuringGreetingStopsBeforeTheInputPrompt()
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            var output = new Output { AfterWrite = cancellation.Cancel };
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new ConsoleParrotReaction(output)
                .ShowConversationGreetingAsync(new("hello", ResponseStyle.Normal), cancellation.Token).AsTask());
            Assert.Single(output.Writes);
        }

        private sealed class LineInput(string? text) : Operation, IConsoleLineInputPort
        {
            public bool Block { get; init; }
            public int Reads { get; private set; }
            public bool Finished { get; private set; }
            public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public override void ForceResetMemoryState() { }
            public async ValueTask<string?> ReadLineAsync(IFlowContext context)
            {
                Reads++;
                Started.SetResult();
                try
                {
                    if (Block) await Task.Delay(Timeout.InfiniteTimeSpan, context.Cancellation.GetToken());
                    return text;
                }
                finally { Finished = true; }
            }
        }

        private sealed class Output : Reaction, IConsoleOutputPort
        {
            public List<(string Text, ConsoleTextStyle Style)> Writes { get; } = [];
            public bool Defer { get; init; }
            public Exception? Failure { get; init; }
            public Action? AfterWrite { get; init; }
            public override void ForceResetMemoryState() { }
            public ValueTask<ReactionEnd> WriteAsync(IFlowContext context, string text, ConsoleTextStyle style = default)
                => RecordAsync(context, text, style);
            public ValueTask<ReactionEnd> WriteLineAsync(IFlowContext context, string text, ConsoleTextStyle style = default)
                => RecordAsync(context, text, style);
            private async ValueTask<ReactionEnd> RecordAsync(IFlowContext context, string text, ConsoleTextStyle style)
            {
                if (Defer) await Task.Yield();
                context.TryGet<object>(out _);
                Writes.Add((text, style));
                AfterWrite?.Invoke();
                return GetEnd(Failure);
            }
        }
    }
}
