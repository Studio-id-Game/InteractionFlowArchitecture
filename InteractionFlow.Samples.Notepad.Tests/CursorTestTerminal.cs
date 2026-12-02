using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Notepad.Default.Entities;
using InteractionFlow.Samples.Notepad.Default.Externals;
using InteractionFlow.Standard.ConsoleSystem.Entities;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Tests
{
    internal sealed class CursorTestTerminal
    {
        public Input Keys { get; } = new();
        public Screen Output { get; }
        public EnvironmentInfo Environment { get; } = new();
        public CursorConsoleState State { get; } = new();
        public CursorConsoleFrame Frame { get; }
        public CursorNotepadOperation Operation { get; }
        public CursorNotepadReaction Reaction { get; }
        public CursorTestTerminal()
        {
            Output = new(Environment);
            Frame = new(Output, Output, Environment);
            Operation = new(Keys, Output, Keys, Frame, State);
            Reaction = new(Output, Frame, State);
        }
        public void Enqueue(ConsoleKey key, char value = '\0', bool control = false)
            => Keys.Queue.Enqueue(new ConsoleKeyInfo(value, key, false, false, control));
        public void Type(string text)
        {
            foreach (var c in text) Enqueue(ConsoleKey.A, c);
        }
        public sealed class Input : Operation, IConsoleLineInputPort, IConsoleKeyInputPort
        {
            public Queue<ConsoleKeyInfo> Queue { get; } = new();
            public Queue<string?> Lines { get; } = new();
            public int KeyReads { get; private set; }
            public Func<IFlowContext, ValueTask<ConsoleKeyInfo>>? ReadOverride { get; set; }
            public override void ForceResetMemoryState() { }
            public ValueTask<string?> ReadLineAsync(IFlowContext context) => new(Lines.Dequeue());
            public ValueTask<ConsoleKeyInfo> ReadKeyAsync(IFlowContext context)
            {
                KeyReads++;
                return ReadOverride != null ? ReadOverride(context) : new(Queue.Dequeue());
            }
        }
        public sealed class EnvironmentInfo : SilentExternal, IConsoleEnvironmentPort
        {
            public (int Width, int Height) Size { get; set; } = (40, 10);
            public bool IsInputRedirected { get; set; }
            public bool IsOutputRedirected { get; set; }
            public override void ForceResetMemoryState() { }
            public Result<ConsolePosition> GetCursorPosition() => new ConsolePosition(0, 0);
            public Result<(int Width, int Height)> GetWindowSize() => Size;
        }
        public sealed class Screen(EnvironmentInfo environment) : Reaction, IConsoleOutputPort, IConsoleScreenPort
        {
            public Dictionary<int, string> Rows { get; } = new();
            public List<ConsolePosition> Positions { get; } = new();
            public List<string> Messages { get; } = new();
            public List<string> AllWrites { get; } = new();
            public ConsolePosition Cursor { get; private set; } = new(0, 0);
            public string? FailAt { get; set; }
            public Exception Failure { get; } = new InvalidOperationException("screen failure");
            public override void ForceResetMemoryState() { }
            public ValueTask<ReactionEnd> ClearAsync(IFlowContext context)
            {
                Rows.Clear();
                Cursor = new(0, 0);
                return new(GetEnd(FailAt == "clear" ? Failure : null));
            }
            public ValueTask<ReactionEnd> SetCursorPositionAsync(IFlowContext context, ConsolePosition position)
            {
                if (position.Left >= environment.Size.Width || position.Top >= environment.Size.Height)
                    throw new ArgumentOutOfRangeException(nameof(position));
                Positions.Add(position);
                Cursor = position;
                return new(GetEnd(FailAt == "position" ? Failure : null));
            }
            public ValueTask<ReactionEnd> WriteAsync(IFlowContext context, string text, ConsoleTextStyle style = default)
            {
                AllWrites.Add(text);
                if (ConsoleTextCells.Width(text) >= environment.Size.Width) throw new InvalidOperationException("Last column was written.");
                Rows[Cursor.Top] = text;
                return new(GetEnd(FailAt == "write" ? Failure : null));
            }
            public ValueTask<ReactionEnd> WriteLineAsync(IFlowContext context, string text, ConsoleTextStyle style = default)
            {
                AllWrites.Add(text);
                Messages.Add(text);
                return new(GetEnd(FailAt == "write" ? Failure : null));
            }
        }
    }
}
