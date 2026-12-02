using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Secure.Entities;
using System;
using System.Security.Cryptography;
using System.Text;

namespace InteractionFlow.Samples.Notepad.Secure.Externals
{
    /// <summary>パスワード由来の鍵と、用途ごとに分離した派生値を作ります。</summary>
    internal static class SecureKeyDerivation
    {
        internal static string Identity(UserId user) => user.IsPublic ? "public" : "user:" + user.Name;
        internal static byte[] Master(SecretPassword password, ReadOnlyMemory<byte> salt)
            => Rfc2898DeriveBytes.Pbkdf2(password.Value, salt.Span, CredentialData.Iterations, HashAlgorithmName.SHA256, 32);
        internal static byte[] Verifier(ReadOnlySpan<byte> master, UserId user)
            => Derive(master, ReadOnlySpan<byte>.Empty, Encoding.UTF8.GetBytes("IFACCOUNT3/verifier|" + Identity(user)));
        internal static byte[] NoteKey(SecureSession session, byte[] salt)
            => Derive(session.MasterKey, salt, AssociatedData(session.User));
        internal static byte[] AssociatedData(UserId user) => Encoding.UTF8.GetBytes("IFN3/notes|" + Identity(user));
        private static byte[] Derive(ReadOnlySpan<byte> master, ReadOnlySpan<byte> salt, byte[] info)
        {
            var result = new byte[32];
            HKDF.DeriveKey(HashAlgorithmName.SHA256, master, result, salt, info);
            return result;
        }
    }
}
