using System.Windows;
using System.Windows.Controls;
using HotelReservation.Desktop.Views.Tache1;
using HotelReservation.Desktop.Views.Tache2;
using HotelReservation.Desktop.Views.Tache3;

namespace HotelReservation.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var u = SessionAdmin.Utilisateur;
        if (u != null)
            TxtUtilisateur.Text = "Connecte : " + u.Prenom + " " + u.Nom + " (" + u.Role + ")";

        // Le menu Employes est reserve a l'Admin.
        MenuEmployes.Visibility = SessionAdmin.EstAdmin ? Visibility.Visible : Visibility.Collapsed;

        Contenu.Content = new TableauDeBordView();
    }

    private void Menu_Click(object sender, RoutedEventArgs e)
    {
        string choix = (string)((MenuItem)sender).Tag;
        switch (choix)
        {
            case "Employes": Contenu.Content = new EmployesView(); break;
            case "Clients": Contenu.Content = new ClientsView(); break;
            case "Types": Contenu.Content = new TypesChambreView(); break;
            case "Tarifs": Contenu.Content = new TarifsView(); break;
            case "Chambres": Contenu.Content = new ChambresView(); break;
            case "Dashboard": Contenu.Content = new TableauDeBordView(); break;
            case "Reservations": Contenu.Content = new ReservationsView(); break;
            case "Paiements": Contenu.Content = new PaiementsView(); break;
            case "Deconnexion":
                SessionAdmin.Utilisateur = null;
                new LoginWindow().Show();
                Close();
                break;
        }
    }
}
