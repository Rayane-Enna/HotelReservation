using System.Windows;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;

namespace HotelReservation.Desktop.Views.Tache1;

// TACHE 1 : formulaire d'ajout / modification d'un employe.
public partial class EmployeFormWindow : Window
{
    private readonly UtilisateurRepository _repo = new UtilisateurRepository();
    private readonly Utilisateur _existant; // null = ajout

    public EmployeFormWindow(Utilisateur existant)
    {
        InitializeComponent();
        _existant = existant;

        if (existant == null)
        {
            TxtTitre.Text = "Nouvel employé";
            CmbRole.SelectedIndex = 0;
        }
        else
        {
            TxtTitre.Text = "Modifier l'employé";
            TxtNom.Text = existant.Nom;
            TxtPrenom.Text = existant.Prenom;
            TxtEmail.Text = existant.Email;
            LblMotDePasse.Text = "Nouveau mot de passe (laisser vide pour ne pas le changer)";
            CmbRole.SelectedIndex = existant.Role == Constantes.Roles.Admin ? 1 : 0;

            // On ne peut pas changer son propre role (sinon l'Admin pourrait perdre ses droits).
            if (SessionAdmin.Utilisateur != null && existant.Id == SessionAdmin.Utilisateur.Id)
                CmbRole.IsEnabled = false;
        }
    }

    private void BtnEnregistrer_Click(object sender, RoutedEventArgs e)
    {
        TxtErreur.Text = "";
        string nom = TxtNom.Text.Trim();
        string prenom = TxtPrenom.Text.Trim();
        string email = TxtEmail.Text.Trim();
        string motDePasse = TxtMotDePasse.Password;
        string role = CmbRole.SelectedIndex == 1 ? Constantes.Roles.Admin : Constantes.Roles.Employe;
        bool ajout = _existant == null;

        // Controles de saisie
        if (nom == "" || prenom == "" || email == "")
        {
            TxtErreur.Text = "Le nom, le prénom et l'e-mail sont obligatoires.";
            return;
        }
        if (!Verifications.EmailValide(email))
        {
            TxtErreur.Text = "L'adresse e-mail n'est pas valide.";
            return;
        }
        if ((ajout || motDePasse != "") && !Verifications.MotDePasseValide(motDePasse))
        {
            TxtErreur.Text = "Le mot de passe doit contenir au moins 8 caractères.";
            return;
        }

        try
        {
            if (_repo.EmailExiste(email, ajout ? (int?)null : _existant.Id))
            {
                TxtErreur.Text = "Cet e-mail est déjà utilisé par un autre employé.";
                return;
            }

            string auteur = SessionAdmin.Utilisateur?.Email;
            if (ajout)
            {
                var u = new Utilisateur
                {
                    Nom = nom, Prenom = prenom, Email = email, Role = role, Actif = true,
                    MotDePasseHash = Securite.Hacher(motDePasse)
                };
                _repo.Ajouter(u);
                Logger.Info("Employé ajouté : " + email + " (" + role + ") par " + auteur);
            }
            else
            {
                var u = new Utilisateur
                {
                    Id = _existant.Id, Nom = nom, Prenom = prenom, Email = email,
                    Role = role, Actif = _existant.Actif
                };
                _repo.Modifier(u);
                if (motDePasse != "") _repo.ChangerMotDePasse(u.Id, Securite.Hacher(motDePasse));
                Logger.Info("Employé modifié : " + email + " (" + role + ") par " + auteur +
                            (motDePasse != "" ? ", mot de passe changé" : ""));
            }

            DialogResult = true; // ferme la fenetre
        }
        catch (InvalidOperationException ex)
        {
            TxtErreur.Text = ex.Message;
        }
        catch (Exception ex)
        {
            Logger.Erreur("Enregistrement d'un employé", ex);
            TxtErreur.Text = "Erreur : " + ex.Message;
        }
    }
}
