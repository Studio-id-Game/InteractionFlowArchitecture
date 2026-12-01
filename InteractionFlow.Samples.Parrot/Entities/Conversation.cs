using System;
using System.Linq;

namespace InteractionFlow.Samples.Parrot.Entities
{
    /// <summary>一回の会話の状態と、入力に対する応答の規則を保持します。</summary>
    internal sealed class Conversation(ConversationPreset preset)
    {
        /// <summary>この会話で使用する不変の設定を取得します。</summary>
        public ConversationPreset Preset { get; } = preset;
        /// <summary>会話が終了したかどうかを取得します。</summary>
        public bool IsFinished { get; private set; }
        /// <summary>会話の設定に従った挨拶を生成します。</summary>
        public ParrotMessage Greeting => new("Parrot: " + Preset.Greeting, Preset.Style);

        /// <summary>入力を応答へ変換し、終了入力の場合は会話を終了します。終了済みの会話への入力は例外にします。</summary>
        public ParrotMessage Respond(ConversationInput input)
        {
            if (IsFinished)
                throw new InvalidOperationException("The conversation has already finished.");
            if (input.Text is null)
            {
                Finish();
                return new("Parrot: See you on the next perch!", Preset.Style);
            }

            var excited = input.Text.Contains("Parrot", StringComparison.Ordinal);
            var reply = string.Join(" ", Enumerable.Repeat(input.Text, excited ? 6 : 3))
                + (excited ? "!!!!!!!!!!" : "!");
            return new("Parrot: " + reply, Preset.Style);
        }

        /// <summary>会話を終了状態にします。繰り返し呼び出しても終了状態を保ちます。</summary>
        public void Finish() => IsFinished = true;
    }
}
