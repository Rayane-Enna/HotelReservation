using System.Windows;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;

namespace HotelReservation.Desktop.Views.Tache1;

// TACHE 1 : formulaire d'ajout / modification d'un client.
// Le mot de passe n'est pas gere ici : c'est le client qui cree son compte sur le site.
public partial class ClientFormWindow : Window
{
    private readonly ClientRepository _repo = new ClientRepository();
    private readonly Client _existant; // null = ajout

    public ClientFormWindow(Client existant)
    {
        InitializeComponent();
        _existant = existant;

        if (existant == null)
        {
            TxtTitre.Text = "Nouveau client";
        }
        else
        {
            TxtTitre.Text = "Modifier le client";
            TxtNom.Text = existant.Nom;
            TxtPrenom.Text = existant.Prenom;
            TxtEmail.Text = existant.Email;
            TxtTelephone.Text = existant.Telephone;
            TxtAdresse.Text = existant.Adresse;
            TxtVille.Text = existant.Ville;
            TxtPays.Text = existant.Pays;
        }
    }

    private void BtnEnregistrer_Click(object sender, RoutedEventArgs e)
    {
        TxtErreur.Text = "";
        string nom = TxtNom.Text.Trim();
        string prenom = TxtPrenom.Text.Trim();
        string email = TxtEmail.Text.Trim();
        bool ajout = _existant == null;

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

        try
        {
            if (_repo.EmailExiste(email, ajout ? (int?)null : _existant.Id))
            {
                TxtErreur.Text = "Cet e-mail est déjà utilisé par un autre client.";
                return;
            }

            var c = new Client
            {
                Id = ajout ? 0 : _existant.Id,
                Nom = nom, Prenom = prenom, Email = email,
                Telephone = TxtTelephone.Text, Adresse = TxtAdresse.Text,
                Ville = TxtVille.Text, Pays = TxtPays.Text
            };

            string auteur = SessionAdmin.Utilisateur?.Email;
            if (ajout)
            {
                _repo.Ajouter(c);
                Logger.Info("Client ajouté : " + email + " (par " + auteur + ")");
            }
            else
            {
                _repo.Modifier(c);
                Logger.Info("Client modifié : " + email + " (par " + auteur + ")");
            }

            DialogResult = true;
        }
        catch (InvalidOperationException ex)
        {
            TxtErreur.Text = ex.Message;
        }
        catch (Exception ex)
        {
            Logger.Erreur("Enregistrement d'un client", ex);
            TxtErreur.Text = "Erreur : " + ex.Message;
        }
    }
}
