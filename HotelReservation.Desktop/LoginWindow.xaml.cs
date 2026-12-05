using System.Windows;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;

namespace HotelReservation.Desktop;

// TACHE 1 : premiere fenetre de l'application. Compte de test : admin@hotel.ma / Admin123!
public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        TxtEmail.Focus();
    }

    private void BtnConnexion_Click(object sender, RoutedEventArgs e)
    {
        TxtErreur.Text = "";
        string email = TxtEmail.Text.Trim();
        string motDePasse = TxtMotDePasse.Password;

        if (email == "" || motDePasse == "")
        {
            TxtErreur.Text = "Saisissez votre e-mail et votre mot de passe.";
            return;
        }

        try
        {
            Utilisateur u = new UtilisateurRepository().Authentifier(email, motDePasse);
            if (u == null)
            {
                // Message volontairement vague : on ne dit pas si c'est l'e-mail ou le mot de passe.
                Logger.Info("Échec de connexion back-office : " + email);
                TxtErreur.Text = "E-mail ou mot de passe incorrect.";
                TxtMotDePasse.Clear();
                return;
            }

            Logger.Info("Connexion back-office : " + u.Email + " (" + u.Role + ")");
            SessionAdmin.Utilisateur = u;
            new MainWindow().Show();
            Close();
        }
        catch (Exception ex)
        {
            Logger.Erreur("Erreur de connexion back-office", ex);
            TxtErreur.Text = "Impossible de se connecter à la base : " + ex.Message;
        }
    }
}
