using System;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace AppSuiteMVC.Services
{
    public class EncryptedPayload
    {
        public string EncryptedKey { get; set; } = "";
        public string CipherText { get; set; } = "";
        public string Nonce { get; set; } = "";
        public string Tag { get; set; } = "";
    }

    public class EncryptionService : IDisposable
    {
        private readonly RSA _rsa;

        public EncryptionService(IConfiguration configuration)
        {
            string privateKeyPath =
                configuration["EncryptionSettings:PrivateKeyPath"]
                ?? throw new InvalidOperationException(
                    "RSA private key path missing.");

            if (!File.Exists(privateKeyPath))
            {
                throw new FileNotFoundException(
                    "RSA private key file not found.",
                    privateKeyPath);
            }

            string privateKeyPem =
                File.ReadAllText(privateKeyPath);

            _rsa = RSA.Create();

            _rsa.ImportFromPem(privateKeyPem);
        }

        public string GetPublicKey()
        {
            return _rsa.ExportSubjectPublicKeyInfoPem();
        }

        public string Decrypt(EncryptedPayload payload)
        {
            if (payload == null)
                throw new ArgumentNullException(nameof(payload));

            if (string.IsNullOrWhiteSpace(payload.EncryptedKey) ||
                string.IsNullOrWhiteSpace(payload.CipherText) ||
                string.IsNullOrWhiteSpace(payload.Nonce) ||
                string.IsNullOrWhiteSpace(payload.Tag))
            {
                throw new ArgumentException(
                    "Encrypted payload contains missing fields.");
            }

            // Limit request size before Base64 decoding
            if (payload.EncryptedKey.Length > 8192 ||
                payload.CipherText.Length > 8192 ||
                payload.Nonce.Length > 128 ||
                payload.Tag.Length > 128)
            {
                throw new ArgumentException(
                    "Encrypted payload exceeds allowed size.");
            }

            byte[] encryptedKey =
                Convert.FromBase64String(payload.EncryptedKey);

            byte[] nonce =
                Convert.FromBase64String(payload.Nonce);

            byte[] cipher =
                Convert.FromBase64String(payload.CipherText);

            byte[] tag =
                Convert.FromBase64String(payload.Tag);

            if (encryptedKey.Length != _rsa.KeySize / 8 ||
                nonce.Length != 12 ||
                tag.Length != 16)
            {
                throw new CryptographicException(
                    "Invalid encrypted payload.");
            }

            byte[] aesKey = Array.Empty<byte>();

            try
            {
                aesKey = _rsa.Decrypt(
                    encryptedKey,
                    RSAEncryptionPadding.OaepSHA256);

                if (aesKey.Length != 32)
                {
                    throw new CryptographicException(
                        "Invalid AES key length.");
                }

                byte[] plain = new byte[cipher.Length];

                try
                {
                    using var aes = new AesGcm(aesKey, 16);

                    aes.Decrypt(
                        nonce,
                        cipher,
                        tag,
                        plain);

                    return Encoding.UTF8.GetString(plain);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(plain);
                }
            }
            finally
            {
                CryptographicOperations.ZeroMemory(aesKey);
            }
        }

        public void Dispose()
        {
            _rsa.Dispose();
        }
    }
}
