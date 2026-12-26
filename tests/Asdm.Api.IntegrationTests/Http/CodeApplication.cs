using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Asdm.Api.IntegrationTests.Http;

/// <summary>
/// Calcule les codes à 6 chiffres comme le fait une application d'authentification (norme TOTP, RFC 6238) :
/// HMAC-SHA1 de la clé partagée et du numéro de la tranche de 30 secondes en cours.
/// </summary>
/// <remarks>Les tests jouent ainsi le rôle du téléphone du membre du bureau.</remarks>
internal static class CodeApplication
{
    public static string Calculer(string cleBase32, DateTimeOffset moment)
    {
        byte[] cle = DecoderBase32(cleBase32);
        Span<byte> compteur = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(compteur, moment.ToUnixTimeSeconds() / 30);

        // SHA-1 est imposé par la norme TOTP et par toutes les applications d'authentification.
#pragma warning disable CA5350
        byte[] empreinte = HMACSHA1.HashData(cle, compteur);
#pragma warning restore CA5350
        int decalage = empreinte[^1] & 0x0F;
        int nombre = (BinaryPrimitives.ReadInt32BigEndian(empreinte.AsSpan(decalage)) & 0x7FFFFFFF) % 1_000_000;
        return nombre.ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static byte[] DecoderBase32(string texte)
    {
        const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        List<byte> octets = [];
        int tampon = 0;
        int bits = 0;

        foreach (char c in texte.TrimEnd('=').ToUpperInvariant())
        {
            tampon = (tampon << 5) | Alphabet.IndexOf(c, StringComparison.Ordinal);
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                octets.Add((byte)(tampon >> bits));
            }
        }

        return [.. octets];
    }
}