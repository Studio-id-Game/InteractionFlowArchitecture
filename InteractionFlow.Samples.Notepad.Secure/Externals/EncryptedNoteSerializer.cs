using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Secure.Entities;
using InteractionFlow.Standard.SerializationSystem.Externals;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Secure.Externals
{
    /// <summary>セッションに対応するファイル鍵で、ノートをAES-256-GCM暗号化・認証します。</summary>
    public sealed class EncryptedNoteSerializer(SecureSession session) : StreamSerializer<NoteContent>
    {
        private const int HeaderSize = 4 + 16 + 12 + 16;
        private const int MaxFileSize = HeaderSize + 3 * (NoteContent.MaxTitleLength + NoteContent.MaxTextLength) + 1;
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        /// <summary>毎回新しいsaltとnonceで暗号化します。借りたStreamは閉じません。</summary>
        public override async Task<Result<Stream>> Serialize(Result<NoteContent> inputValue, Result<Stream> refData)
        {
            if (!inputValue.HasValue(out var content)) return inputValue.Error!;
            if (!refData.HasValue(out var stream)) return refData.Error!;
            session.EnsureActive();
            byte[] encrypted;
            try { encrypted = Encrypt(content); }
            catch (Exception error) when (error is CryptographicException or EncoderFallbackException) { return error; }
            try { await stream.WriteAsync(encrypted); return stream; }
            catch (IOException error) { return error; }
        }

        /// <summary>サイズ・形式・認証タグを検証して復号します。認証失敗では内容を返さず、平文バッファを消去します。</summary>
        public override async Task<Result<NoteContent>> Deserialize(Result<Stream> inputData, Result<NoteContent> refValue)
        {
            if (!inputData.HasValue(out var stream)) return inputData.Error!;
            session.EnsureActive();
            using var data = new MemoryStream();
            var buffer = new byte[8192];
            try
            {
                int count;
                while ((count = await stream.ReadAsync(buffer)) != 0)
                {
                    if (data.Length + count > MaxFileSize) return new FormatException("Encrypted note exceeds the size limit.");
                    data.Write(buffer, 0, count);
                }
            }
            catch (IOException error) { return error; }
            try { return Decrypt(data.ToArray()); }
            catch (Exception error) when (error is CryptographicException or ArgumentException or FormatException)
            { return error; }
        }

        private byte[] Encrypt(NoteContent content)
        {
            var salt = RandomNumberGenerator.GetBytes(16);
            var nonce = RandomNumberGenerator.GetBytes(12);
            var titleBytes = Utf8.GetByteCount(content.Title);
            var plain = new byte[titleBytes + 1 + Utf8.GetByteCount(content.Text)];
            byte[]? key = null;
            try
            {
                key = SecureKeyDerivation.NoteKey(session, salt);
                Utf8.GetBytes(content.Title.AsSpan(), plain);
                plain[titleBytes] = (byte)'\n';
                Utf8.GetBytes(content.Text.AsSpan(), plain.AsSpan(titleBytes + 1));
                var result = new byte[HeaderSize + plain.Length];
                "IFN3"u8.CopyTo(result);
                salt.CopyTo(result, 4);
                nonce.CopyTo(result, 20);
                using var aes = new AesGcm(key, 16);
                aes.Encrypt(nonce, plain, result.AsSpan(HeaderSize), result.AsSpan(32, 16), SecureKeyDerivation.AssociatedData(session.User));
                return result;
            }
            finally
            {
                if (key != null) CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(plain);
            }
        }

        private NoteContent Decrypt(byte[] data)
        {
            if (data.Length < HeaderSize || !data.AsSpan(0, 4).SequenceEqual("IFN3"u8)) throw new FormatException("Unsupported encrypted note format.");
            var key = SecureKeyDerivation.NoteKey(session, data.AsSpan(4, 16).ToArray());
            var plain = new byte[data.Length - HeaderSize];
            try
            {
                using var aes = new AesGcm(key, 16);
                aes.Decrypt(data.AsSpan(20, 12), data.AsSpan(HeaderSize), data.AsSpan(32, 16), plain, SecureKeyDerivation.AssociatedData(session.User));
                var split = Array.IndexOf(plain, (byte)'\n');
                if (split < 0) throw new FormatException("Missing title separator.");
                return new NoteContent(Utf8.GetString(plain, 0, split), Utf8.GetString(plain, split + 1, plain.Length - split - 1));
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(plain);
            }
        }
    }
}
