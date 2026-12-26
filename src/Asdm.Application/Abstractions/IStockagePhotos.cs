namespace Asdm.Application.Abstractions;

/// <summary>Les formats d'image acceptés pour les photos du site.</summary>
public enum FormatImage
{
    Jpeg,
    Png,
    Webp,
}

/// <summary>
/// Range les photos téléversées par le bureau et renvoie leur adresse publique.
/// </summary>
/// <remarks>
/// Aujourd'hui sur le disque de l'API ; plus tard dans un service d'images (Cloudinary ou autre, module 11).
/// Changer de service ne touchera qu'à l'Infrastructure : les cas d'usage ne voient que cette interface.
/// </remarks>
public interface IStockagePhotos
{
    /// <summary>Enregistre l'image sous un nom NOUVEAU (jamais celui choisi par l'utilisateur) et renvoie son adresse.</summary>
    Task<Uri> EnregistrerAsync(ReadOnlyMemory<byte> contenu, FormatImage format, CancellationToken annulation);

    /// <summary>Supprime une image enregistrée par ce service. Une adresse inconnue est ignorée.</summary>
    Task SupprimerAsync(Uri adresse, CancellationToken annulation);
}