using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;
using HotelReservation.Data.Services;

namespace HotelReservation.Desktop.Views.Tache1;

// TACHE 1 : gestion des clients + fiche client avec historique des reservations.
public partial class ClientsView : UserControl
{
    private const int Taille = 10;
    private readonly ClientRepository _repo = new ClientRepository();
    private int _page = 1;
    private int _nbPages = 1;
    private string _tri = "Nom";
    private bool _croissant = true;

    public ClientsView()
    {
        InitializeComponent();

        // Supprimer et importer : Admin seulement.
        if (!SessionAdmin.EstAdmin)
        {
            BtnSupprimer.Visibility = Visibility.Collapsed;
            BtnImporter.Visibility = Visibility.Collapsed;
        }
        Charger();
    }

    private void Charger()
    {
        try
        {
            PageResult<Client> res = _repo.Lister(TxtRecherche.Text, _tri, _croissant, _page, Taille);
            if (res.NbPages > 0 && _page > res.NbPages)
            {
                _page = res.NbPages;
                res = _repo.Lister(TxtRecherche.Text, _tri, _croissant, _page, Taille);
            }

            DgClients.ItemsSource = res.Items;
            _nbPages = Math.Max(1, res.NbPages);
            TxtPage.Text = "Page " + _page + " / " + _nbPages + "  (" + res.Total + " client(s))";
            BtnPrecedent.IsEnabled = _page > 1;
            BtnSuivant.IsEnabled = _page < _nbPages;
            AfficherFiche(null);
        }
        catch (Exception ex)
        {
            MessagesUi.Erreur(ex);
        }
    }

    private Client Selection()
    {
        var c = DgClients.SelectedItem as Client;
        if (c == null) MessagesUi.Attention("Sélectionnez d'abord un client dans la liste.");
        return c;
    }

    // ---------- Fiche client ----------

    private void DgClients_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        AfficherFiche(DgClients.SelectedItem as Client);
    }

    private void AfficherFiche(Client c)
    {
        if (c == null)
        {
            TxtFiche.Text = "Sélectionnez un client pour voir sa fiche.";
            DgReservations.ItemsSource = null;
            return;
        }

        TxtFiche.Text =
            c.NomComplet + "\n" +
            "E-mail : " + c.Email + "\n" +
            "Téléphone : " + (c.Telephone ?? "-") + "\n" +
            "Adresse : " + (c.Adresse ?? "-") + "\n" +
            "Ville : " + (c.Ville ?? "-") + "\n" +
            "Pays : " + (c.Pays ?? "-") + "\n" +
            "Client depuis le " + c.DateCreation.ToString("dd/MM/yyyy") + "\n" +
            "Compte sur le site : " + (string.IsNullOrEmpty(c.MotDePasseHash) ? "non" : "oui");

        try
        {
            // Methode fournie par la Tache 3 (liste vide tant qu'elle n'est pas terminee).
            DgReservations.ItemsSource = new ReservationRepository().GetByClient(c.Id);
        }
        catch (Exception ex)
        {
            DgReservations.ItemsSource = null;
            Logger.Erreur("Historique des réservations du client " + c.Id, ex);
        }
    }

    // ---------- Recherche, tri, pagination ----------

    private void BtnRechercher_Click(object sender, RoutedEventArgs e)
    {
        _page = 1;
        Charger();
    }

    private void TxtRecherche_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            _page = 1;
            Charger();
        }
    }

    private void DgClients_Sorting(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        string colonne = e.Column.SortMemberPath;
        if (string.IsNullOrEmpty(colonne)) return;

        if (_tri == colonne) _croissant = !_croissant;
        else
        {
            _tri = colonne;
            _croissant = true;
        }
        _page = 1;
        Charger();

        foreach (DataGridColumn c in DgClients.Columns) c.SortDirection = null;
        e.Column.SortDirection = _croissant ? ListSortDirection.Ascending : ListSortDirection.Descending;
    }

    private void BtnPrecedent_Click(object sender, RoutedEventArgs e)
    {
        if (_page > 1)
        {
            _page--;
            Charger();
        }
    }

    private void BtnSuivant_Click(object sender, RoutedEventArgs e)
    {
        if (_page < _nbPages)
        {
            _page++;
            Charger();
        }
    }

    // ---------- Actions ----------

    private void BtnAjouter_Click(object sender, RoutedEventArgs e)
    {
        var fenetre = new ClientFormWindow(null) { Owner = Window.GetWindow(this) };
        if (fenetre.ShowDialog() == true) Charger();
    }

    private void BtnModifier_Click(object sender, RoutedEventArgs e)
    {
        Modifier();
    }

    private void DgClients_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DgClients.SelectedItem is Client) Modifier();
    }

    private void Modifier()
    {
        Client c = Selection();
        if (c == null) return;
        var fenetre = new ClientFormWindow(c) { Owner = Window.GetWindow(this) };
        if (fenetre.ShowDialog() == true) Charger();
    }

    private void BtnSupprimer_Click(object sender, RoutedEventArgs e)
    {
        if (!SessionAdmin.EstAdmin) return;
        Client c = Selection();
        if (c == null) return;
        if (!MessagesUi.Confirmer("Supprimer définitivement le client " + c.NomComplet + " ?")) return;

        try
        {
            _repo.Supprimer(c.Id);
            Logger.Info("Client supprimé : " + c.Email + " (par " + SessionAdmin.Utilisateur?.Email + ")");
            Charger();
        }
        catch (Exception ex)
        {
            MessagesUi.Erreur(ex); // "Ce client a des réservations, suppression impossible."
        }
    }

    private void BtnImporter_Click(object sender, RoutedEventArgs e)
    {
        if (!SessionAdmin.EstAdmin) return;
        var dialogue = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Importer des clients (Nom;Prenom;Email;Telephone;Adresse;Ville;Pays)",
            Filter = "Fichiers CSV (*.csv)|*.csv"
        };
        if (dialogue.ShowDialog() != true) return;

        try
        {
            ImportResultat r = new ImportExportService().ImporterClients(dialogue.FileName);
            MessagesUi.ResultatImport(r);
            _page = 1;
            Charger();
        }
        catch (IOException ex)
        {
            MessagesUi.Attention("Impossible de lire le fichier (est-il ouvert dans Excel ?)\n" + ex.Message);
        }
        catch (Exception ex)
        {
            MessagesUi.Erreur(ex);
        }
    }

    private void BtnExporter_Click(object sender, RoutedEventArgs e)
    {
        var dialogue = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Exporter les clients",
            Filter = "Fichiers CSV (*.csv)|*.csv",
            FileName = "clients_" + DateTime.Now.ToString("yyyy-MM-dd") + ".csv"
        };
        if (dialogue.ShowDialog() != true) return;

        try
        {
            new ImportExportService().ExporterClients(dialogue.FileName);
            MessagesUi.Info("Export terminé :\n" + dialogue.FileName);
        }
        catch (IOException ex)
        {
            MessagesUi.Attention("Impossible d'écrire le fichier (est-il ouvert dans Excel ?)\n" + ex.Message);
        }
        catch (Exception ex)
        {
            MessagesUi.Erreur(ex);
        }
    }
}
