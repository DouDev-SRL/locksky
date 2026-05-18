using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Locksky.API.Services;

public class TokenService
{
    // genera un token temporal cifrado con AES-256-GCM a partir de un payload arbitrario
    public string Encrypt(object payload, string keyHex)
    {
        var key = Convert.FromHexString(keyHex);
        var plaintext = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));

        var nonce = new byte[AesGcm.NonceByteSizes.MaxSize];
        var tag = new byte[AesGcm.TagByteSizes.MaxSize];
        var ciphertext = new byte[plaintext.Length];

        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(key, AesGcm.TagByteSizes.MaxSize);
        aes.Encrypt(nonce, plaintext, ciphertext, tag);

        // empaquetamos nonce + tag + ciphertext en base64 para mandarlo por HTTP
        var result = new byte[nonce.Length + tag.Length + ciphertext.Length];
        nonce.CopyTo(result, 0);
        tag.CopyTo(result, nonce.Length);
        ciphertext.CopyTo(result, nonce.Length + tag.Length);

        return Convert.ToBase64String(result);
    }
}
