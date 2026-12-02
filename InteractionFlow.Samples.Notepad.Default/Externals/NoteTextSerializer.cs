using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Standard.SerializationSystem.Externals;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Default.Externals
{
    /// <summary>タイトルを先頭行、本文を残りの行とするUTF-8テキストへ変換します。</summary>
    public sealed class NoteTextSerializer : TextSerializer<NoteContent>
    {
        /// <summary>タイトルと本文をLFで区切ります。借りたStreamの寿命は基底クラスの契約に従います。</summary>
        public override Task<Result<string>> Serialize(Result<NoteContent> inputValue, Result<string> refText)
            => Task.FromResult(inputValue.HasValue(out var note)
                ? Result<string>.CreateSuccess(note.Title + "\n" + note.Text)
                : inputValue.Error!);

        /// <summary>タイトル行と本文を復元し、内容の規則を検証します。不正なデータは失敗として返します。</summary>
        public override Task<Result<NoteContent>> Deserialize(Result<string> inputText, Result<NoteContent> refValue)
        {
            if (!inputText.HasValue(out var text)) return Task.FromResult<Result<NoteContent>>(inputText.Error!);
            var normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
            var separator = normalized.IndexOf('\n');
            if (separator < 0) return Task.FromResult<Result<NoteContent>>(new FormatException("Missing title separator."));
            try { return Task.FromResult<Result<NoteContent>>(new NoteContent(normalized[..separator], normalized[(separator + 1)..])); }
            catch (ArgumentException error) { return Task.FromResult<Result<NoteContent>>(error); }
        }
    }
}
