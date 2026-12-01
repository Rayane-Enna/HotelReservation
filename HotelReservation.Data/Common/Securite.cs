using System.Security.Cryptography;
using System.Text;

namespace HotelReservation.Data.Common;

public static class Securite
{
    // SHA-256 en hexadecimal minuscule (64 caracteres).
    public static string Hacher(string motDePasse)
    {
        byte[] octets = SHA256.HashData(Encoding.UTF8.GetBytes(motDePasse ?? ""));
        return Convert.ToHexString(octets).ToLowerInvariant();
    }
}
