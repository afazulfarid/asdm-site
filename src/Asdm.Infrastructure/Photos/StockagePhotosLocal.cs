using Asdm.Application.Abstractions;

using Microsoft.Extensions.Options;

namespace Asdm.Infrastructure.Photos;

/// <summary>Réglages du stockage des photos (section « Photos » de la configuration).</summary>
public sealed class StockagePhotosOptions
{
    public const string Section = "Photos";

    /// <summary>Dossier du serveur où les fichiers sont écrits.</summary>
    public string Dossier { get; set; } = "photos-televersees";

    /// <summary>Adresse publique de ce dossier, terminée par « / » (l'API le sert sous /photos/).</summary>
    public Uri UrlPublique { get; set; } = new("https://localhost:7188/photos/");
}

/// <summary>
/// Stockage TEMPORAIRE des photos sur le disque de l'API, en attendant le service d'images du module 11.
/// </summary>
/// <remarks>
/// Chaque fichier reçoit un nom neuf et imprévisible (un Guid) avec l'extension de son VRAI format :
/// le nom choisi par l'utilisateur n'est jamais utilisé (il pourrait contenir « ../ » ou « .exe »).
/// </remarks>
internal sealed class StockagePhotosLocal(IOptions<StockagePhotosOptions> options) : IStockagePhotos
{
    private readonly StockagePhotosOptions _options = options.Value;

    public async Task<Uri> EnregistrerAsync(ReadOnlyMemory<byte> contenu, FormatImage format, CancellationToken annulation)
    {
        string extension = format switch
        {
            FormatImage.Jpeg => ".jpg",
            FormatImage.Png => ".png",
            FormatImage.Webp => ".webp",
            _ => throw new ArgumentOutOfRangeException(nameof(format)),
        };

        string nom = $"{Guid.NewGuid():N}{extension}";
        Directory.CreateDirectory(_options.Dossier);
        await File.WriteAllBytesAsync(Path.Combine(_options.Dossier, nom), contenu, annulation);

        return new Uri(_options.UrlPublique, nom);
    }

    public Task SupprimerAsync(Uri adresse, CancellationToken annulation)
    {
        string? nom = NomDuFichier(adresse);
        if (nom is not null)
        {
            File.Delete(Path.Combine(_options.Dossier, nom)); // ne lève pas d'erreur si le fichier n'existe déjà plus
        }

        return Task.CompletedTask;
    }

    /// <summary>Seules les adresses de NOTRE dossier, avec un simple nom de fichier, sont acceptées.</summary>
    private string? NomDuFichier(Uri adresse)
    {
        string prefixe = _options.UrlPublique.AbsoluteUri;
        if (!adresse.AbsoluteUri.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase))
        {
            return null; // une photo ancienne ou externe : on n'y touche pas
        }

        string nom = adresse.AbsoluteUri[prefixe.Length..];
        return nom.Length > 0 && nom == Path.GetFileName(nom) && nom.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
            ? nom
            : null;
    }
}