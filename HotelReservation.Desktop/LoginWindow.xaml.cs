using System.Windows;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;

namespace HotelReservation.Desktop;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    private void BtnConnexion_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string email = TxtEmail.Text.Trim();
            Utilisateur u = new UtilisateurRepository().Authentifier(email, TxtMotDePasse.Password);
            if (u == null)
            {
                Logger.Info("Echec de connexion : " + email);
                TxtErreur.Text = "E-mail ou mot de passe incorrect";
                return;
            }
            Logger.Info("Connexion : " + u.Email + " (" + u.Role + ")");
            Ouvrir(u);
        }
        catch (Exception ex)
        {
            Logger.Erreur("Erreur de connexion", ex);
            TxtErreur.Text = "Erreur : " + ex.Message;
        }
    }

    // Mode dev provisoire : l'Id 1 est l'admin cree par CreerBase.sql.
    private void BtnDev_Click(object sender, RoutedEventArgs e)
    {
        Ouvrir(new Utilisateur
        {
            Id = 1, Nom = "Admin", Prenom = "Dev", Email = "dev@hotel.ma",
            Role = Constantes.Roles.Admin, Actif = true
        });
    }

    private void Ouvrir(Utilisateur u)
    {
        SessionAdmin.Utilisateur = u;
        new MainWindow().Show();
        Close();
    }
}
