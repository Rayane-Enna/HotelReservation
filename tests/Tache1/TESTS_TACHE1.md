# Tests de la Tâche 1 (utilisateurs, clients, authentification, logs)

Préparation : base créée avec `Database/CreerBase.sql`, solution compilée (0 échec).

Comptes de test :
- Back-office : `admin@hotel.ma` / `Admin123!` (Admin)
- Site web : `client@hotel.ma` / `Admin123!`

Fichiers de test (dans ce dossier) :
- `clients_25.csv` : 25 clients valides (pagination, recherche, tri)
- `clients_erreurs.csv` : 10 lignes dont 2 fausses (ligne 4 : e-mail invalide, ligne 8 : e-mail déjà en base)
- `employes_test.csv` : 4 employés dont 2 faux (ligne 4 : rôle inconnu, ligne 5 : mot de passe trop court)

Cochez chaque test réussi. Faites une capture d'écran des résultats importants pour le rapport.

## A. Connexion au back-office (projet de démarrage : HotelReservation.Desktop)

| # | Action | Résultat attendu | OK |
|---|---|---|---|
| A1 | Cliquer « Se connecter » sans rien saisir | « Saisissez votre e-mail et votre mot de passe. » | ☐ |
| A2 | `admin@hotel.ma` + mauvais mot de passe | « E-mail ou mot de passe incorrect. » | ☐ |
| A3 | `admin@hotel.ma` / `Admin123!` | Le menu s'ouvre, la barre du bas affiche « Connecte : Hotel Admin (Admin) », le menu **Employés** est visible | ☐ |
| A4 | Menu Déconnexion | Retour à la fenêtre de connexion | ☐ |

## B. Employés (connecté en Admin)

| # | Action | Résultat attendu | OK |
|---|---|---|---|
| B1 | Employés → Importer CSV → `employes_test.csv` | « 2 importé(s), 2 ignoré(s) » avec « Ligne 4 : rôle inconnu (Directeur) » et « Ligne 5 : mot de passe trop court » | ☐ |
| B2 | Réimporter le même fichier | « 0 importé(s), 4 ignoré(s) » (e-mails déjà utilisés ou lignes fausses) | ☐ |
| B3 | Ajouter un employé avec un e-mail déjà pris | « Cet e-mail est déjà utilisé par un autre employé. » | ☐ |
| B4 | Ajouter un employé avec un mot de passe de 5 caractères | « Le mot de passe doit contenir au moins 8 caractères. » | ☐ |
| B5 | Filtre « Employe » puis Rechercher | Seuls les employés apparaissent | ☐ |
| B6 | Cliquer 2 fois sur l'en-tête « Nom » | Tri A→Z puis Z→A | ☐ |
| B7 | Sélectionner son propre compte (admin) → Supprimer | « Vous ne pouvez pas supprimer votre propre compte. » | ☐ |
| B8 | Désactiver `ali.reception@hotel.ma`, se déconnecter, se connecter avec `ali.reception@hotel.ma` / `Employe123!` | Connexion refusée | ☐ |
| B9 | Réactiver Ali, se reconnecter avec son compte | Connexion OK, le menu **Employés n'est pas visible** | ☐ |

## C. Clients (connecté en Admin)

| # | Action | Résultat attendu | OK |
|---|---|---|---|
| C1 | Clients → Importer CSV → `clients_25.csv` | « 25 importé(s), 0 ignoré(s) » | ☐ |
| C2 | Regarder la pagination | 26 clients (25 + le client de test) → « Page 1 / 3 », 10 lignes par page ; Suivant / Précédent fonctionnent | ☐ |
| C3 | Rechercher `ben` | 3 clients : Benali, Bennani, Benjelloun | ☐ |
| C4 | Cliquer sur l'en-tête « Ville » deux fois | Tri par ville croissant puis décroissant | ☐ |
| C5 | Importer `clients_erreurs.csv` | « 8 importé(s), 2 ignoré(s) » avec « Ligne 4 : e-mail invalide » et « Ligne 8 : e-mail déjà utilisé (client@hotel.ma) » | ☐ |
| C6 | Ajouter un client sans e-mail | « Le nom, le prénom et l'e-mail sont obligatoires. » | ☐ |
| C7 | Sélectionner un client | La fiche à droite affiche ses informations (historique vide tant que la Tâche 3 n'est pas faite) | ☐ |
| C8 | Double-clic sur un client, changer la ville, Enregistrer | La liste affiche la nouvelle ville | ☐ |
| C9 | Supprimer un client importé | Il disparaît de la liste | ☐ |
| C10 | Exporter CSV, puis ouvrir le fichier dans Excel | Tous les clients, accents corrects, même format que l'import | ☐ |
| C11 | Se connecter avec le compte Employe (Ali) → Clients | Les boutons **Supprimer** et **Importer CSV** sont cachés | ☐ |

## D. Site web (projet de démarrage : HotelReservation.Web)

| # | Action | Résultat attendu | OK |
|---|---|---|---|
| D1 | Inscription avec `client@hotel.ma` | « Cet e-mail est déjà utilisé. Connectez-vous. » | ☐ |
| D2 | Inscription avec 2 mots de passe différents | « Les deux mots de passe ne sont pas identiques. » | ☐ |
| D3 | Inscription correcte (nouvel e-mail) | Retour à l'accueil, message « Bienvenue … », menu « Bonjour <prénom> » + Déconnexion | ☐ |
| D4 | Déconnexion puis Connexion avec un mauvais mot de passe | « E-mail ou mot de passe incorrect. » | ☐ |
| D5 | Connexion correcte | Menu « Bonjour <prénom> » | ☐ |
| D6 | Cliquer sur « Bonjour … » (profil), changer la ville, Enregistrer | « Vos informations ont été enregistrées. » | ☐ |
| D7 | Changer le mot de passe avec un mauvais mot de passe actuel | « Le mot de passe actuel est incorrect. » | ☐ |
| D8 | Changer le mot de passe correctement, se déconnecter, se reconnecter avec le nouveau | Connexion OK | ☐ |
| D9 | Déconnecté, cliquer « Mes réservations » | Redirection vers la page de connexion ; après connexion, retour sur « Mes réservations » | ☐ |
| D10 | Créer un client dans le back-office (sans compte), puis s'inscrire sur le site avec le même e-mail | Inscription acceptée, **pas de doublon** dans la liste des clients (le compte est complété) | ☐ |

## E. Base de données et logs

| # | Action | Résultat attendu | OK |
|---|---|---|---|
| E1 | Dans SSMS : `SELECT Email, MotDePasseHash FROM Clients` | Aucun mot de passe en clair : hash de 64 caractères (ou NULL pour les clients sans compte) | ☐ |
| E2 | Ouvrir `logs/log_AAAA-MM-JJ.txt` à la racine de la solution | Lignes `[INFO]` pour : connexions réussies et échouées (back-office et web), inscriptions, ajouts / modifications / suppressions, imports et exports | ☐ |
