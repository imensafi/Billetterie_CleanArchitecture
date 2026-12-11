# Billetterie — API ASP.NET Core 9 (Examen .NET, Sujet 3)

Billetterie d'événements : lieux, artistes, événements, types de billets, **paiement en ligne (simulé)**, **réservation avec paiement au point de vente le plus proche du domicile**, **QR code** des billets, statistiques.

Architecture : **Clean Architecture** (Domain ← Application ← Infrastructure / Api), **CQRS + MediatR**, **Repository + Unit of Work**, **EF Core Code First**, **Identity + JWT**, pagination partout, Swagger.

## 1. Lancer
Prérequis : .NET 9 SDK, SQL Server LocalDB (chaîne `cnx` dans `Billetterie.Api/appsettings.json`).

```powershell
# 1) créer la migration (nouvelles colonnes : paiement, QR code, points de vente, domicile)
dotnet ef migrations add AddPaiementQrPointsVente --project Billetterie.Infrastructure --startup-project Billetterie.Api
# (si une migration "AddModePaiement" a été créée sans être appliquée : dotnet ef migrations remove, puis relancer la commande ci-dessus)

# 2) lancer l'API (applique les migrations + données de démo)
dotnet run --project Billetterie.Api --launch-profile http
```
Swagger : http://localhost:5194/swagger

| Compte | Email | Mot de passe |
|---|---|---|
| Admin | admin@billetterie.com | Admin@12345 |
| Spectateur démo | spectateur@billetterie.com | Spectateur@12345 |

## 2. Parcours d'achat
1. `GET /api/achats/modes-paiement` : modes proposés.
2. **Paiement en ligne** (`CarteBancaire` / `PortefeuilleMobile`, simulé, aucun numéro de carte) → `POST /api/achats` → statut **Confirme**, référence `PAY-…`, QR code disponible.
3. **Réservation** (`PointDeVente`) :
   - `PUT /api/spectateurs/moi/domicile` enregistre le domicile (latitude/longitude) ;
   - `GET /api/points-vente/proches` renvoie les points triés par distance (formule de Haversine) ; sans coordonnées, le domicile enregistré est utilisé ;
   - `POST /api/achats` avec `"modePaiement":"PointDeVente","pointDeVenteId":N` → statut **Reserve**, à payer sous 48 h (au plus tard 2 h avant l'événement).
4. **QR code** : `GET /api/achats/{id}/qrcode` (image PNG, contenu `BILLETTERIE:TKT-…`). Pour une réservation, le QR sert à payer sur place.
5. À l'agence, l'agent (Admin) scanne le QR : `POST /api/achats/confirmer-paiement` → **Confirme**.
6. À l'entrée : `POST /api/achats/scanner` → **Utilise** (un QR n'est accepté qu'une fois).
7. Réservation non payée à temps : annulée automatiquement (tâche de fond toutes les 5 min), billets remis en vente.
8. `DELETE /api/achats/{id}` : annule un achat ou une réservation et remet les billets en vente.

Statuts d'un achat : `Reserve` → `Confirme` → `Utilise` ; `Annule` possible avant l'événement.

## 3. Routes
| Domaine | Routes | Accès |
|---|---|---|
| Auth | `POST /api/auth/register`, `POST /api/auth/login` | public |
| Lieux | `GET /api/lieux`, `GET/{id}`, `POST`, `PUT/{id}`, `DELETE/{id}` | écriture : Admin |
| Artistes | `/api/artistes` (CRUD), `POST /api/uploads/images` | écriture : Admin |
| Événements | `GET /api/evenements?q=&date=&lieuId=&page=&pageSize=`, `GET/{id}`, `GET/{id}/types-billets`, `GET/{id}/statistiques`, `POST`, `PUT`, `DELETE` | stats et écriture : Admin |
| Types de billets | `GET/POST/PUT/DELETE /api/types-billets` | écriture : Admin |
| Points de vente | `GET /api/points-vente`, `GET /proches`, `GET/{id}`, `POST`, `PUT`, `DELETE` | écriture : Admin |
| Spectateurs | `GET /api/spectateurs/moi`, `PUT /api/spectateurs/moi/domicile` | Spectateur |
| Achats | `modes-paiement`, `POST`, `mes-achats`, `GET`, `GET/{id}`, `GET/{id}/qrcode`, `DELETE/{id}` | Spectateur / propriétaire |
| Contrôle | `POST /api/achats/confirmer-paiement`, `POST /api/achats/scanner` | Admin |
| Rôles | `/api/roles` (créer, renommer, supprimer, attribuer, retirer, lister) | Admin |

Codes HTTP : 200, 201, 204, 400 (validation / règle métier), 401, 403, 404, 409 (stock épuisé, déjà payé, déjà utilisé…). Erreurs au format `ProblemDetails`. Listes paginées : `{ items, page, pageSize, totalCount, totalPages }`.

## 4. Correspondance avec le barème
| Critère | Où |
|---|---|
| EF Core Code First | `Billetterie.Domain/Models`, `Infrastructure/Persistence` (ApplicationContext), `Infrastructure/Migrations`, `DataSeeder` |
| API REST et pagination | `Billetterie.Api/Controllers`, `Application/DTOs` |
| Repository Pattern | interfaces `Application/Interfaces`, implémentations `Infrastructure/Repositories`, DI `AddInfrastructure()` |
| Identity + JWT | `AuthController`, `Infrastructure/Services/TokenService` |
| Gestion des rôles | `RolesController`, `[Authorize(Roles = …)]` |
| async / await | handlers, repositories, tâche de fond |
| Qualité et livrables | ce README, Swagger (Bearer), `GlobalExceptionHandler` |
| Bonus Unit of Work | `IUnitOfWork` / `UnitOfWork` |
| Bonus CQRS + MediatR | `Application/Features/*` |
| Bonus Clean Architecture | 4 projets, dépendances vers l'intérieur |

## 5. Points techniques
- **Stock sans survente** : décrément atomique (`QuantiteRestante >= quantité`) dans une transaction + contrainte SQL.
- **Paiement simulé** : aucun vrai débit, aucune donnée de carte stockée.
- **QR code** : bibliothèque QRCoder (PNG) ; code aléatoire non devinable, index unique. Un QR couvre toute la commande (quantité N).
- **Anciens achats** (créés avant les QR codes) : le code est généré à la première demande de QR.
- **Dates** : heure locale du serveur (`DateTime.Now`).
