# Billetterie — Clean Architecture (4 projets)

```
Billetterie.sln
├── Billetterie.Domain          entités + enums + AppRoles                (ne dépend de RIEN)
├── Billetterie.Application     DTOs, interfaces, Features (CQRS/MediatR)  → Domain
├── Billetterie.Infrastructure  EF Core, Identity, repositories, UoW, JWT, seeders, migrations → Application
└── Billetterie.Api             controllers, Program.cs, middleware, wwwroot → Application + Infrastructure
```

Règle : les dépendances vont toujours vers l'intérieur. Domain et Application ne référencent ni EF Core ni ASP.NET.

| Dossier | Contenu |
|---|---|
| Domain/Models | Lieu, Artiste, Evenement, TypeBillet, Spectateur, Achat (+ StatutAchat, ModePaiement), PointDeVente, AppRoles |
| Application/Interfaces | ILieuRepository… IAchatRepository, IUnitOfWork, ICurrentUserService |
| Application/Features | Lieux, Evenements, TypesBillets, Achats : Query/Command + Handler (MediatR) |
| Application/DTOs, Exceptions, Common | DTOs + MappingProfile, erreurs métier, PaginationDefaults |
| Application/DependencyInjection.cs | `AddApplication()` : MediatR + AutoMapper |
| Infrastructure/Persistence | ApplicationContext, ApplicationUser, IdentitySeeder, DataSeeder |
| Infrastructure/Repositories | implémentations des repositories, UnitOfWork, QueryableExtensions |
| Infrastructure/Services | ITokenService, TokenService (JWT) |
| Infrastructure/Migrations | tes migrations (namespace mis à jour) |
| Infrastructure/DependencyInjection.cs | `AddInfrastructure()` + `InitialiseDatabaseAsync()` |
| Api | Controllers, Middleware/GlobalExceptionHandler, Services/CurrentUserService, Program.cs |

## Commandes
- Lancer : `dotnet run --project Billetterie.Api --launch-profile http`
- Nouvelle migration (le DbContext est dans Infrastructure) :
  `dotnet ef migrations add NomMigration --project Billetterie.Infrastructure --startup-project Billetterie.Api`
- Visual Studio (Console du gestionnaire de package) : projet par défaut = Billetterie.Infrastructure, projet de démarrage = Billetterie.Api.

## Remarques
- Les migrations existantes sont conservées ; seuls leurs namespaces ont changé (la base existante reste compatible).
- `ApplicationUser` hérite d'`IdentityUser` : il est dans Infrastructure, pas dans Domain.
- AuthController et RolesController utilisent Identity directement (couche Api → Infrastructure).
- Non compilé côté assistant : compiler dans Visual Studio (Build > Rebuild Solution).
