namespace InteractionFlow.Samples.Parrot.Entities
{
    /// <summary>表示する本文と、実行環境に依存しない表示設定を表します。</summary>
    internal sealed record ParrotMessage(string Text, ResponseStyle Style);
}
