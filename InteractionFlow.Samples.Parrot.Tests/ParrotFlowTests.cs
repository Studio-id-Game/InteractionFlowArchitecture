using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.ExternalPorts;
using InteractionFlow.Samples.Parrot.Interactions;
using InteractionFlow.Samples.Parrot.SystemFlows;
using InteractionFlow.Standard.ConsoleSystem.Externals;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.Parrot.Tests
{
    public sealed class ParrotFlowTests
    {
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public async Task PresetsUseTheSameConversationAndPassTheirInputAndPresentationSettings(int index)
        {
            var preset = ConversationPresets.All[index];
            var input = new Input([new ParrotMenu.Start(preset), new ParrotMenu.Exit()],
                [new("hello"), new(null)]);
            var output = new Output();
            var application = CreateApplication(input, output, new Cancellation());
            var menu = new ParrotMenu(ConversationPresets.All);
            using var context = new FlowContext().With(menu);

            var end = await application.ExecuteAsync(context);

            Assert.False(end.HasException, end.Exception?.ToString());
            Assert.True(menu.ExitRequested);
            Assert.Same(preset, menu.PreviousPreset);
            Assert.Equal(new[] { preset.InputSource, preset.InputSource }, input.Sources);
            Assert.Equal(new[] { "Parrot: " + preset.Greeting, "Parrot: hello hello hello!",
                "Parrot: See you on the next perch!" }, output.Messages.Select(message => message.Text));
            Assert.All(output.Messages, message => Assert.Equal(preset.Style, message.Style));
        }

        [Fact]
        public async Task InvalidAndMissingPreviousChoicesReturnToTheMenuAndRepeatStartsAFreshConversation()
        {
            var preset = ConversationPresets.CustomGreeting;
            var input = new Input([new ParrotMenu.RepeatLast(), new ParrotMenu.Unknown(),
                new ParrotMenu.Start(preset), new ParrotMenu.RepeatLast(), new ParrotMenu.Exit()],
                [new(null), new(null)]);
            var output = new Output();
            var menu = new ParrotMenu(ConversationPresets.All);
            using var context = new FlowContext().With(menu);

            var end = await CreateApplication(input, output, new Cancellation()).ExecuteAsync(context);

            Assert.False(end.HasException, end.Exception?.ToString());
            Assert.Equal(5, output.MenuShows);
            Assert.Contains("No previous conversation yet.", output.MenuMessages);
            Assert.Contains("That perch doesn't exist. Choose a conversation.", output.MenuMessages);
            Assert.Equal(2, output.Conversations.Count);
            Assert.NotSame(output.Conversations[0], output.Conversations[1]);
            Assert.All(output.Conversations, conversation => Assert.Same(preset, conversation.Preset));
        }

        [Theory]
        [InlineData("hello", "Parrot: hello hello hello!")]
        [InlineData("Parrot", "Parrot: Parrot Parrot Parrot Parrot Parrot Parrot!!!!!!!!!!")]
        public void ConversationOwnsReplyAndFinishRules(string text, string expected)
        {
            var conversation = new Conversation(ConversationPresets.Normal);
            Assert.Equal(expected, conversation.Respond(new(text)).Text);
            Assert.False(conversation.IsFinished);
            conversation.Respond(new(null));
            Assert.True(conversation.IsFinished);
            Assert.Throws<InvalidOperationException>(() => conversation.Respond(new(text)));
        }

        [Fact]
        public async Task MenuDisplayFailureStopsBeforeReadingInput()
        {
            var failure = new InvalidOperationException("menu output");
            var input = new Input([], []);
            var output = new Output { ShowFailure = failure };
            using var context = new FlowContext().With(new ParrotMenu(ConversationPresets.All));

            var end = await CreateApplication(input, output, new Cancellation()).ExecuteAsync(context);

            Assert.Same(failure, end.Exception);
            Assert.Equal(0, input.MenuReads);
        }

        [Fact]
        public async Task ResponseFailureStopsWithoutStartingAnotherTurnOrReturningToTheMenu()
        {
            var failure = new InvalidOperationException("response output");
            var input = new Input([new ParrotMenu.Start(ConversationPresets.Normal)], [new("hello")]);
            var output = new Output { ResponseFailure = failure };
            using var context = new FlowContext().With(new ParrotMenu(ConversationPresets.All));

            var end = await CreateApplication(input, output, new Cancellation()).ExecuteAsync(context);

            Assert.Same(failure, end.Exception);
            Assert.Single(input.Sources);
            Assert.Equal(1, output.MenuShows);
        }

        [Fact]
        public async Task TimeLimitFinishesThePendingInputAndAllowsTheNextConversation()
        {
            var timed = ConversationPresets.TimedAutomatic with { TimeLimit = TimeSpan.FromMilliseconds(10) };
            var input = new Input([new ParrotMenu.Start(timed), new ParrotMenu.Start(ConversationPresets.Normal),
                new ParrotMenu.Exit()], [new(null)]) { BlockAutomaticInput = true };
            var output = new Output();
            var cancellation = new Cancellation();
            var menu = new ParrotMenu(ConversationPresets.All);
            using var context = new FlowContext().With(menu);

            var end = await CreateApplication(input, output, cancellation).ExecuteAsync(context)
                .WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);

            Assert.False(end.HasException, end.Exception?.ToString());
            Assert.True(menu.ExitRequested);
            Assert.Equal(1, cancellation.Handled);
            Assert.Equal(0, input.ActiveReads);
            Assert.Equal(1, input.CompletedAutomaticReads);
            Assert.Equal(new[] { ConversationInputSource.Automatic, ConversationInputSource.Manual }, input.Sources);
            Assert.False(context.Cancellation.IsCancellationRequested);
        }

        [Theory]
        [InlineData(-1d)]
        [InlineData(2147483648d)]
        public async Task InvalidTimeLimitIsRejectedBeforeStartingConversation(double milliseconds)
        {
            var preset = ConversationPresets.TimedAutomatic with { TimeLimit = TimeSpan.FromMilliseconds(milliseconds) };
            var input = new Input([new ParrotMenu.Start(preset)], []);
            var output = new Output();
            using var context = new FlowContext().With(new ParrotMenu(ConversationPresets.All));

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                CreateApplication(input, output, new Cancellation()).ExecuteAsync(context));

            Assert.Empty(input.Sources);
            Assert.Empty(output.Messages);
        }

        private static ParrotApplication CreateApplication(Input input, Output output, Cancellation cancellation)
        {
            var exception = new ConsoleExceptionHandling { ThrowException = true };
            var select = new SelectConversation(input, output, exception, cancellation);
            var conversation = new ConversationFlow(new BeginConversation(output, exception, cancellation),
                new ExchangeMessage(input, output, exception, cancellation));
            return new(select, conversation);
        }

        private sealed class Input(IEnumerable<ParrotMenu.Choice> choices, IEnumerable<ConversationInput> messages)
            : Operation, IMenuOperation, IConversationOperation
        {
            private readonly Queue<ParrotMenu.Choice> choices = new(choices);
            private readonly Queue<ConversationInput> messages = new(messages);
            public List<ConversationInputSource> Sources { get; } = [];
            public int MenuReads { get; private set; }
            public bool BlockAutomaticInput { get; init; }
            public int ActiveReads { get; private set; }
            public int CompletedAutomaticReads { get; private set; }
            public override void ForceResetMemoryState() { }

            public ValueTask<ParrotMenu.Choice> ReadMenuChoiceAsync(IReadOnlyList<ConversationPreset> presets, CancellationToken token)
            {
                token.ThrowIfCancellationRequested();
                MenuReads++;
                return new(choices.Dequeue());
            }

            public async ValueTask<ConversationInput> ReadConversationInputAsync(ConversationInputSource source, CancellationToken token)
            {
                Sources.Add(source);
                if (!BlockAutomaticInput || source != ConversationInputSource.Automatic)
                    return messages.Dequeue();
                ActiveReads++;
                try
                {
                    await Task.Delay(Timeout.InfiniteTimeSpan, token);
                    throw new InvalidOperationException("The automatic input should have been canceled.");
                }
                finally { ActiveReads--; CompletedAutomaticReads++; }
            }
        }

        private sealed class Output : Reaction, IMenuReaction, IConversationReaction
        {
            public List<ParrotMessage> Messages { get; } = [];
            public List<string> MenuMessages { get; } = [];
            public List<Conversation> Conversations { get; } = [];
            public int MenuShows { get; private set; }
            public Exception? ShowFailure { get; init; }
            public Exception? ResponseFailure { get; init; }
            public override void ForceResetMemoryState() { }

            public ValueTask<ReactionEnd> ShowMenuAsync(ParrotMenu menu, CancellationToken token)
            {
                MenuShows++;
                return new(GetEnd(ShowFailure));
            }
            public ValueTask<ReactionEnd> ApplyMenuChoiceAndShowResultAsync(ParrotMenu menu, ParrotMenu.Choice choice, CancellationToken token)
            {
                MenuMessages.Add(choice.Apply(menu));
                return new(GetEnd());
            }
            public ValueTask<ReactionEnd> ShowConversationGreetingAsync(ParrotMessage greeting, CancellationToken token)
            {
                Messages.Add(greeting);
                return new(GetEnd());
            }
            public ValueTask<ReactionEnd> ApplyConversationInputAndShowResponseAsync(Conversation conversation, ConversationInput input, CancellationToken token)
            {
                Conversations.Add(conversation);
                Messages.Add(conversation.Respond(input));
                return new(GetEnd(ResponseFailure));
            }
        }

        private sealed class Cancellation : CancellationHandling
        {
            public int Handled { get; private set; }
            public override void ForceResetMemoryState() { }
            protected override ValueTask<ReactionEnd> AfterCancellationCoreAsync(
                IFlowContext context, OperationCanceledException exception, Result waitAndResetResult)
            {
                Handled++;
                return new(GetEnd(waitAndResetResult));
            }
        }
    }
}
