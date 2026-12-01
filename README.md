# Mini-projet DotNet : application de reservation d'hotel

Equipe : Rayane Ennachachibi, Soufiane Moussaoui, Mohamed Gueye. Rendu le 13/12/2026.

La specification complete (base, noms de classes, taches 1/2/3) est dans `docs/Specification_Mini_Projet_DotNet.pdf`.

## Demarrage (a faire chez chacun)

1. **Base de donnees** : ouvrir `Database/CreerBase.sql` dans SQL Server Management Studio (connecte a `localhost\SQLEXPRESS`) et l'executer (F5). Elle cree `HotelDB`, les 9 tables et des donnees de test. Chaque PC a sa propre base locale.
2. **Solution** : ouvrir `HotelReservation.sln` (Fichier > Ouvrir > Projet/Solution), puis clic droit sur la solution > *Restaurer les packages NuGet*.
3. **Compiler** : Generer > Generer la solution. Elle doit compiler sans erreur.
4. **Lancer** : clic droit sur la solution > *Definir les projets de demarrage* > choisir `HotelReservation.Desktop` ou `HotelReservation.Web`.
   - Back-office : le bouton *Entrer sans connexion (mode dev)* ouvre l'application sans identifiant, tant que la Tache 1 n'a pas fini la connexion.
   - Site web : http://localhost:5080 (les pages des taches affichent « a faire »).
5. **Branche** : `git checkout -b tache1` (ou `tache2`, `tache3`).

Si le nom de ton instance SQL Server est different, change la chaine de connexion dans `HotelReservation.Web/appsettings.json` et dans `HotelReservation.Data/Common/Db.cs`.

## Qui touche a quoi

| Tache | Dossiers / fichiers |
|---|---|
| 1 - Utilisateurs, clients, authentification, logs | `Repositories/UtilisateurRepository`, `ClientRepository`, `Services/ImportExportService`, `Common/*`, `Desktop/LoginWindow`, `Views/Tache1`, `Web/AccountController`, `Views/Account`, `Helpers` |
| 2 - Chambres, disponibilite, tableau de bord | `Repositories/TypeChambre*`, `ImageChambre*`, `Tarif*`, `Chambre*`, `Indisponibilite*`, `Services/TarifService`, `TableauDeBordService`, `Views/Tache2`, `Web/ChambresController`, `Views/Chambres` |
| 3 - Reservations, paiements, e-mail, QR, PDF | `Repositories/Reservation*`, `Paiement*`, `Services/EmailService`, `QrCodeService`, `PdfService`, `Views/Tache3`, `Web/ReservationsController`, `Views/Reservations` |

## Etat du squelette

- Les 9 modeles, `Constantes`, `PageResult<T>`, `Db`, `Logger`, `Securite` et `Chemins` sont **termines**.
- Toutes les methodes d'echange entre les taches (partie 4.5 de la specification) existent avec leur signature finale et un **corps provisoire** (liste vide, 0 ou null). Chaque proprietaire les remplace par la vraie implementation, sans changer la signature.
- Les menus WPF et les pages web sont des **coquilles vides** a remplir.

## Regles d'equipe

- On ne travaille jamais directement sur `main` : branche personnelle puis pull request relue par un autre.
- Chacun ne modifie que ses fichiers (tableau ci-dessus). Pour un fichier partage (`MainWindow`, `_Layout`, `Program.cs`), on ajoute seulement sa ligne et on previent l'equipe.
- On ne renomme jamais une table, une colonne, une classe ou une methode de la specification sans l'accord de tous.
- Jamais de mot de passe reel dans le depot (SMTP compris).
