using System.Security.Cryptography;
using System.Text;

public class DataEncryption
{
    private readonly IHttpContextAccessor _http;

    public DataEncryption(IHttpContextAccessor http)
    {
        _http = http;
    }

    private byte[] GetKey()
    {
        var key = _http.HttpContext?.Session.GetString("EncKey");
        if (string.IsNullOrEmpty(key))
            throw new UnauthorizedAccessException("Session key not found");
        return Convert.FromBase64String(key);
    }

    public string Encrypt(string plainText)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = GetKey();
            aes.GenerateIV();

            using (var encryptor = aes.CreateEncryptor())
            {
                byte[] input = Encoding.UTF8.GetBytes(plainText);
                byte[] enc = encryptor.TransformFinalBlock(input, 0, input.Length);
                return Convert.ToBase64String(aes.IV) + ":" + Convert.ToBase64String(enc);
            }
        }
    }

    public string Decrypt(string encryptedText)
    {
        if (string.IsNullOrEmpty(encryptedText))
            throw new Exception("Encrypted text is null or empty");

        string[] parts = encryptedText.Split(':');
        if (parts.Length != 2)
            throw new Exception("Invalid encrypted text format");

        byte[] iv = Convert.FromBase64String(parts[0]);
        byte[] cipher = Convert.FromBase64String(parts[1]);

        using (Aes aes = Aes.Create())
        {
            aes.Key = GetKey();
            aes.IV = iv;

            using (var decryptor = aes.CreateDecryptor())
            {
                byte[] dec = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);
                return Encoding.UTF8.GetString(dec);
            }
        }
    }
}
