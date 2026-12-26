using Asdm.Application.Abstractions;

namespace Asdm.Application.Commun;

/// <summary>Contrôle d'un fichier envoyé comme photo, avant de l'accepter.</summary>
/// <remarks>
/// On ne fait confiance ni au nom du fichier (« photo.jpg » peut contenir n'importe quoi),
/// ni au type annoncé par le navigateur : on lit les premiers octets du fichier, sa « signature »,
/// qui dit vraiment de quel format il s'agit.
/// </remarks>
public static class VerificationImage
{
    /// <summary>5 Mo : largement assez pour une photo de téléphone, assez peu pour ne pas encombrer le serveur.</summary>
    public const int TailleMax = 5 * 1024 * 1024;

    public static Resultat<FormatImage> Verifier(ReadOnlySpan<byte> contenu)
    {
        if (contenu.IsEmpty)
        {
            return Resultat.Echec<FormatImage>(Erreur.Validation("Le fichier est vide."));
        }

        if (contenu.Length > TailleMax)
        {
            return Resultat.Echec<FormatImage>(Erreur.Validation("La photo dépasse 5 Mo. Réduisez-la avant de l'envoyer."));
        }

        return Reconnaitre(contenu) is { } format
            ? Resultat.Succes(format)
            : Resultat.Echec<FormatImage>(Erreur.Validation("Ce fichier n'est pas une photo JPEG, PNG ou WebP."));
    }

    private static FormatImage? Reconnaitre(ReadOnlySpan<byte> octets)
    {
        if (octets.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return FormatImage.Jpeg;
        }

        if (octets.StartsWith((ReadOnlySpan<byte>)[0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return FormatImage.Png;
        }

        // WebP : « RIFF », 4 octets de taille, puis « WEBP ».
        if (octets.Length >= 12 && octets[..4].SequenceEqual("RIFF"u8) && octets[8..12].SequenceEqual("WEBP"u8))
        {
            return FormatImage.Webp;
        }

        return null;
    }
}