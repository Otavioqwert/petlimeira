using System.Security.Cryptography;
using System.Text;

namespace PetLimeira.Services;

public static class HashService
{
    /// <summary>
    /// Gera SHA-256 em hex minúsculo, idêntico ao SHA2(texto, 256) do MySQL/MariaDB.
    /// </summary>
    public static string Sha256(string texto)
    {
        var bytes = Encoding.UTF8.GetBytes(texto);
        var hash  = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}