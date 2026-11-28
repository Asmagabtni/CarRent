# CarRent – Car Rental Management System (ASP.NET Core MVC)

Application complète de gestion de location de voitures avec 4 acteurs :
**Administrator, Employee, Customer, Fleet Manager**.

## 1. Prérequis
- Visual Studio 2022/2026 (charge de travail **ASP.NET et développement web**)
- **.NET 10 SDK** (`dotnet --version` doit afficher 10.x)
  - Si tu as seulement .NET 8 : dans `CarRent.csproj`, remplace `net10.0` par `net8.0` et `10.0.*` par `8.0.*` (3 packages).
- SQL Server LocalDB (installé avec Visual Studio) ou SQL Server Express

## 2. Lancer le projet
1. Visual Studio > **File > Open > Project/Solution** > choisis `CarRent.csproj`.
2. Attends la restauration des packages NuGet (internet nécessaire).
3. Appuie sur **F5** (profil `https`).
4. Au premier démarrage, la base `CarRentDb` est **créée automatiquement** et remplie (rôles, 4 comptes, catégories, 6 voitures).

En terminal :
```
dotnet restore
dotnet run
```

> Si tu utilises SQL Server au lieu de LocalDB, modifie `ConnectionStrings:DefaultConnection` dans `appsettings.json`,
> par exemple `Server=localhost\\SQLEXPRESS;Database=CarRentDb;Trusted_Connection=True;TrustServerCertificate=True`.

## 3. Comptes de démonstration
| Rôle | Email | Mot de passe |
|---|---|---|
| Administrator | admin@carrent.com | Admin@123 |
| Employee | employee@carrent.com | Employee@123 |
| Fleet Manager | fleet@carrent.com | Fleet@123 |
| Customer | customer@carrent.com | Customer@123 |

## 4. Scénario de test complet (à faire dans cet ordre)
1. **Customer** : Our cars > Reserve (choisir *Delivery* pour tester la livraison) > My reservations (statut Pending).
2. **Employee** : Dashboard > Process > **Confirm** (voiture -> Reserved) > **Create rental contract**.
3. **Fleet Manager** : Deliveries > Assign > Prepare vehicle > Confirm delivery.
4. **Employee** : ouvrir le contrat > **Record payment** > **Confirm pickup** (voiture -> **Rented**).
5. **Employee** : **Confirm return** (voiture -> Unavailable, en attente d'inspection).
6. **Fleet Manager** : Dashboard > Inspect : choisir *Needs cleaning* (statut Cleaning) puis Maintenance > Details > Completed > Fleet cars > **Mark ready** (voiture -> Available).
7. **Admin** : Dashboard, Reports, Payments, Expenses, User roles.

## 4 bis. Thème bleu
- Tout le thème est dans **`wwwroot/css/site.css`** : change les variables de la section « 1. COULEURS » (`--blue-600`, `--grad-main`...) et tout le site change de couleur.
- Aucune couleur grise : les textes secondaires, bordures, tableaux et badges utilisent des bleus.
- Statuts = classes `status-success / primary / info / warning / danger / dark / secondary` (voir `Helpers/Ui.cs`).
- Cartes de statistiques : partial `Views/Shared/_StatCard.cshtml` (`StatCardVM`).
- Page Reports : graphique Chart.js. Pages d'erreur 404/403 : `Home/Status`.
- Page Login : boutons « Demo accounts » qui remplissent le formulaire.

## 5. Règles métier implémentées (dossier `Services/`)
| Règle | Où |
|---|---|
| Disponibilité (chevauchement, maintenance, indisponible) | `AvailabilityService` |
| Revérification à la confirmation | `ReservationService.ConfirmAsync` |
| Annulation client au moins 2 jours avant | `ReservationService.CancelAsync` |
| Pickup : contrat Active + voiture Rented | `RentalService.ConfirmPickupAsync` |
| Retour : voiture jamais Available automatiquement | `RentalService.ConfirmReturnAsync` |
| Inspection : Ready / Cleaning / Maintenance | `FleetService.InspectAsync` |
| Paiement ≤ reste à payer | `PaymentService` |
| Sécurité par rôle | `[Authorize(Roles = ...)]` sur chaque contrôleur |

## 6. Structure
```
Controllers/  14 contrôleurs + AppController (classe de base)
Models/       entités + enums (CarStatus, ReservationStatus...)
Data/         ApplicationDbContext + DbInitializer (données de démo) + DbExtensions (requêtes réutilisables)
Services/     logique métier
ViewModels/   objets transportés vers les vues
Views/        pages Razor (Bootstrap 5 + thème bleu)
Helpers/      Ui.cs : couleurs de statut, montants, dates
wwwroot/      css, js, images/cars (photos téléversées)
```

## 7. Utiliser les migrations (recommandé pour la soutenance)
Par défaut le projet utilise `EnsureCreated()` (simple). Pour des migrations EF Core :
1. Dans `Data/DbInitializer.cs`, remplace `await db.Database.EnsureCreatedAsync();` par `await db.Database.MigrateAsync();`
2. Supprime la base `CarRentDb` (SSMS ou `Drop-Database`).
3. Package Manager Console : `Add-Migration InitialCreate` puis `Update-Database`.

## 8. Répartition à 4
| Membre | Fichiers |
|---|---|
| 1 – Auth + Admin | Account, Admin, Employees, Categories, Dashboard |
| 2 – Customer + Cars | Home, Cars, Reservations (Create/Mine/Cancel), Payments (Mine), Rentals (Mine) |
| 3 – Employee | Customers, Reservations (Confirm/Reject), Rentals, Payments |
| 4 – Fleet | Fleet, Maintenance, Deliveries, Expenses |

## 9. Questions possibles à la soutenance
- Différence entre **Authentication** et **Authorization** ? (`UseAuthentication` vs `[Authorize]`)
- Pourquoi un **Service** plutôt que du code dans le Controller ? (séparation des responsabilités, réutilisation)
- Relation 1-N (Category -> Cars) et 1-0..1 (Reservation -> Rental) : comment sont-elles configurées ? (`ApplicationDbContext.OnModelCreating`)
- Pourquoi `DeleteBehavior.Restrict` ? (garder l'historique, éviter les « multiple cascade paths »)
- À quoi sert `[ValidateAntiForgeryToken]` / `AutoValidateAntiforgeryToken` ? (protection CSRF)
- Pourquoi une voiture ne redevient-elle pas Available après le retour ? (inspection obligatoire)
- Rôle de `DbInitializer` ? (création de la base et données initiales)
