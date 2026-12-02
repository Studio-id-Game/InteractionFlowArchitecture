using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Notepad.Secure.Entities;
using InteractionFlow.Standard.SerializationSystem.Externals;
using System;
using System.Globalization;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Secure.Externals
{
    /// <summary>バージョン・反復回数・salt・検証値を4行のテキストへ変換します。</summary>
    public sealed class CredentialSerializer : TextSerializer<CredentialData>
    {
        /// <summary>パスワードや鍵を含めずに認証情報を保存します。</summary>
        public override Task<Result<string>> Serialize(Result<CredentialData> inputValue, Result<string> refText)
        {
            if (!inputValue.HasValue(out var data)) return Task.FromResult<Result<string>>(inputValue.Error!);
            return Task.FromResult<Result<string>>("IFACCOUNT3\n" + CredentialData.Iterations.ToString(CultureInfo.InvariantCulture)
                + "\n" + Convert.ToBase64String(data.Salt.Span) + "\n" + Convert.ToBase64String(data.Verifier.Span));
        }
        /// <summary>形式・バージョン・反復回数と配列長を検証します。破損を未登録とは扱いません。</summary>
        public override Task<Result<CredentialData>> Deserialize(Result<string> inputText, Result<CredentialData> refValue)
        {
            if (!inputText.HasValue(out var text)) return Task.FromResult<Result<CredentialData>>(inputText.Error!);
            var lines = text.Replace("\r\n", "\n").Split('\n');
            if (text.Length > 1024 || lines.Length != 4 || lines[0] != "IFACCOUNT3"
                || lines[1] != CredentialData.Iterations.ToString(CultureInfo.InvariantCulture))
                return Task.FromResult<Result<CredentialData>>(new FormatException("Unsupported or corrupt account file."));
            try { return Task.FromResult<Result<CredentialData>>(new CredentialData(Convert.FromBase64String(lines[2]), Convert.FromBase64String(lines[3]))); }
            catch (Exception error) when (error is FormatException or ArgumentException)
            { return Task.FromResult<Result<CredentialData>>(error); }
        }
    }
}
