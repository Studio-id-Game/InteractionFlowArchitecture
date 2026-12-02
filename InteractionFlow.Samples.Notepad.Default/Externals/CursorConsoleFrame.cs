using InteractionFlow.Core.Entities.Architectures;
using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.Notepad.Default.Entities;
using InteractionFlow.Standard.ConsoleSystem.Entities;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Default.Externals
{
    /// <summary>カーソル版の選択画面と編集画面に共通する、Standard Portによる画面描画です。</summary>
    public sealed class CursorConsoleFrame(IConsoleScreenPort screen, IConsoleOutputPort output, IConsoleEnvironmentPort environment) : IFlowSubNode
    {
        /// <summary>画面・出力・端末情報への依存です。</summary>
        public ReadOnlyMemory<IDependencyNode> Dependency => new IDependencyNode[] { screen, output, environment };
        /// <summary>リダイレクトと、小さすぎる端末を拒否して現在のサイズを取得します。</summary>
        public (int Width, int Height) GetSize()
        {
            if (environment.IsInputRedirected || environment.IsOutputRedirected)
                throw new NotSupportedException("Cursor UI requires an interactive terminal. Use --line.");
            var size = environment.GetWindowSize();
            size.ThrowIfError();
            size.HasValue(out var value);
            if (value.Width < 24 || value.Height < 8) throw new NotSupportedException("Cursor UI requires at least 24 columns and 8 rows.");
            return value;
        }
        /// <summary>画面を消去します。失敗は呼び出し元へ保持して返します。</summary>
        public async ValueTask<ReactionEnd> ClearAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            using var context = new FlowContext();
            return await screen.ClearAsync(context);
        }
        /// <summary>最終列と最終行への書き込みを避けて各行を描画し、指定位置へカーソルを置きます。</summary>
        public async ValueTask<ReactionEnd> DrawAsync(IReadOnlyList<string> rows, (int Width, int Height) size,
            ConsolePosition cursor, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            using var context = new FlowContext();
            var end = await screen.ClearAsync(context);
            if (end.HasException) return end;
            for (var row = 0; row < Math.Min(rows.Count, size.Height - 1); row++)
            {
                token.ThrowIfCancellationRequested();
                end = await screen.SetCursorPositionAsync(context, new(0, row));
                if (end.HasException) return end;
                end = await output.WriteAsync(context, ConsoleTextCells.Slice(rows[row], 0, size.Width - 1));
                if (end.HasException) return end;
            }
            return await screen.SetCursorPositionAsync(context, cursor);
        }
    }
}
