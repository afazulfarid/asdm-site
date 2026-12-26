# Site web de l'ASDM

Site de l'**Association pour la Solidarité et le Développement de Monimoimdji** (association loi 1901, Neuilly-sur-Marne / Fomboni, Comores).

- Site public : `www.asdm-monimoimdji.fr` (Blazor WebAssembly, Azure Static Web Apps)
- API : `api.asdm-monimoimdji.fr` (ASP.NET Core 10, Azure Container Apps)
- Base de données : Azure SQL Database (SQL Server), offre gratuite
- Paiements : uniquement HelloAsso

## Structure (Clean Architecture)

```
asdm-site/
├─ src/
│  ├─ Asdm.Domain/          entités et règles métier (ne dépend de rien)
│  ├─ Asdm.Application/     cas d'usage, interfaces, DTO, validation
│  ├─ Asdm.Infrastructure/  EF Core + SQL Server, e-mails, photos, HelloAsso
│  ├─ Asdm.Api/             API ASP.NET Core (endpoints, Identity, CORS)
│  └─ Asdm.Client/          site Blazor WebAssembly (pages publiques + /admin)
├─ tests/
│  ├─ Asdm.Domain.Tests/
│  ├─ Asdm.Application.Tests/
│  └─ Asdm.Api.IntegrationTests/
├─ Directory.Build.props    réglages communs à tous les projets
├─ .editorconfig            style de code
└─ global.json              version du SDK .NET
```

Sens des dépendances : `Api → Infrastructure → Application → Domain`.
Le site Blazor ne parle qu'à l'API, en HTTPS. Un test (`ArchitectureTests`) vérifie ces règles.

## Démarrer

Prérequis : SDK .NET 10, Git, SQL Server LocalDB (installé avec Visual Studio) et, pour créer des migrations, l'outil EF Core :
`dotnet tool install --global dotnet-ef`. Docker Desktop sera nécessaire au module 10 (tests Testcontainers).

```bash
dotnet build     # compile toute la solution
dotnet test      # lance les tests (ils créent puis suppriment leurs propres bases LocalDB)
dotnet run --project src/Asdm.Api --launch-profile https      # API → https://localhost:7188/scalar
dotnet run --project src/Asdm.Client --launch-profile https   # site → https://localhost:7139
```

En développement, l'API crée et met à jour la base locale « Asdm » toute seule au démarrage, et la remplit
de données de démonstration fictives (« Exemple : … »). La documentation de l'API (OpenAPI) s'ouvre sur `/scalar`.

### Espace du bureau (`/admin`)

Il n'y a pas d'inscription sur le site : les comptes du bureau se créent sur le serveur, avec une commande.
Elle tire au sort un mot de passe provisoire et l'affiche une seule fois.

```bash
dotnet run --project src/Asdm.Api -- creer-compte-bureau prenom.nom@exemple.fr
dotnet run --project src/Asdm.Api -- reinitialiser-compte-bureau prenom.nom@exemple.fr   # oubli, téléphone perdu, compte bloqué
```

À la première connexion sur `https://localhost:7139/admin`, la personne configure la double authentification
(application Google Authenticator, Microsoft Authenticator ou FreeOTP) avant de pouvoir modifier le site.
En local, les photos téléversées vont dans `src/Asdm.Api/photos-televersees/` (ignoré par Git).

### Formulaire de contact et e-mails (Brevo)

Un message envoyé sur `/contact` est enregistré en base, puis le bureau est prévenu par e-mail (adresse
`Contact:EmailBureau` d'`appsettings.json`). Les messages se lisent dans l'espace du bureau, rubrique « Messages ».
Ils sont supprimés automatiquement après 12 mois (`Contact:DureeConservationJours`) par une tâche planifiée de l'API.
Anti-spam : champ piège invisible pour les humains, et 5 messages au plus par adresse IP toutes les 10 minutes.

Sans configuration, rien n'est envoyé en local (un avertissement s'affiche dans le journal de l'API), mais le
formulaire fonctionne et les messages apparaissent dans l'espace du bureau. Pour envoyer de vrais e-mails, créez
un compte gratuit sur [Brevo](https://www.brevo.com), validez une adresse d'expédition, puis rangez la clé d'API
dans les secrets locaux (jamais dans un fichier du dépôt) :

```bash
dotnet user-secrets set "Brevo:CleApi" "xkeysib-…" --project src/Asdm.Api
dotnet user-secrets set "Brevo:EmailExpediteur" "adresse.validee@exemple.fr" --project src/Asdm.Api
```

Les tests n'envoient jamais de vrai e-mail, même avec une clé configurée. En production, l'API refuse de démarrer
si Brevo n'est pas configuré.

## Avancement des modules

| Module | Contenu | État |
|---|---|---|
| 0 | Poste de travail | ✅ |
| 1 | Squelette de la solution | ✅ |
| 2 | Pages publiques (Blazor) | ✅ |
| 3 | Le Domaine | ✅ |
| 4 | La couche Application | ✅ |
| 5 | Base de données SQL Server | ✅ |
| 6 | L'API | ✅ |
| 7 | Espace admin | ✅ |
| 8 | Formulaire de contact | ✅ |
| 9 | Compteur HelloAsso | ⏳ |
| 10 | Qualité | ⏳ |
| 11 | Mise en ligne | ⏳ |

Tout se développe et se teste en local (SQL Server LocalDB) jusqu'au module 10 ;
la mise en ligne complète sur Azure arrive au module 11.
