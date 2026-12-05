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

// TACHE 1 : gestion des employes (ecran reserve a l'Admin).
public partial class EmployesView : UserControl
{
    private const int Taille = 10;
    private readonly UtilisateurRepository _repo = new UtilisateurRepository();
    private int _page = 1;
    private int _nbPages = 1;
    private string _tri = "Nom";
    private bool _croissant = true;

    public EmployesView()
    {
        InitializeComponent();

        // Securite : meme si le menu est cache, on bloque l'ecran pour un Employe.
        if (!SessionAdmin.EstAdmin)
        {
            IsEnabled = false;
            return;
        }
        Charger();
    }

    private string RoleChoisi()
    {
        switch (CmbRole.SelectedIndex)
        {
            case 1: return Constantes.Roles.Admin;
            case 2: return Constantes.Roles.Employe;
            default: return null;
        }
    }

    private void Charger()
    {
        try
        {
            PageResult<Utilisateur> res = _repo.Lister(TxtRecherche.Text, RoleChoisi(), _tri, _croissant, _page, Taille);

            // Si la page n'existe plus (apres une suppression ou un filtre), on revient a la derniere.
            if (res.NbPages > 0 && _page > res.NbPages)
            {
                _page = res.NbPages;
                res = _repo.Lister(TxtRecherche.Text, RoleChoisi(), _tri, _croissant, _page, Taille);
            }

            DgEmployes.ItemsSource = res.Items;
            _nbPages = Math.Max(1, res.NbPages);
            TxtPage.Text = "Page " + _page + " / " + _nbPages + "  (" + res.Total + " employé(s))";
            BtnPrecedent.IsEnabled = _page > 1;
            BtnSuivant.IsEnabled = _page < _nbPages;
        }
        catch (Exception ex)
        {
            MessagesUi.Erreur(ex);
        }
    }

    private Utilisateur Selection()
    {
        var u = DgEmployes.SelectedItem as Utilisateur;
        if (u == null) MessagesUi.Attention("Sélectionnez d'abord un employé dans la liste.");
        return u;
    }

    private bool EstMoi(Utilisateur u)
    {
        return SessionAdmin.Utilisateur != null && u.Id == SessionAdmin.Utilisateur.Id;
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

    private void DgEmployes_Sorting(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true; // on trie en SQL, pas en memoire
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

        foreach (DataGridColumn c in DgEmployes.Columns) c.SortDirection = null;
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
        var fenetre = new EmployeFormWindow(null) { Owner = Window.GetWindow(this) };
        if (fenetre.ShowDialog() == true) Charger();
    }

    private void BtnModifier_Click(object sender, RoutedEventArgs e)
    {
        Modifier();
    }

    private void DgEmployes_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DgEmployes.SelectedItem is Utilisateur) Modifier();
    }

    private void Modifier()
    {
        Utilisateur u = Selection();
        if (u == null) return;
        var fenetre = new EmployeFormWindow(u) { Owner = Window.GetWindow(this) };
        fenetre.ShowDialog();
        Charger(); // recharge dans tous les cas (annulation comprise)
    }

    private void BtnActiver_Click(object sender, RoutedEventArgs e)
    {
        Utilisateur u = Selection();
        if (u == null) return;
        if (EstMoi(u))
        {
            MessagesUi.Attention("Vous ne pouvez pas désactiver votre propre compte.");
            return;
        }

        bool nouvelEtat = !u.Actif;
        string action = nouvelEtat ? "activer" : "désactiver";
        if (!MessagesUi.Confirmer("Voulez-vous " + action + " le compte de " + u.Prenom + " " + u.Nom + " ?")) return;

        try
        {
            _repo.ChangerActif(u.Id, nouvelEtat);
            Logger.Info("Employé " + (nouvelEtat ? "activé" : "désactivé") + " : " + u.Email +
                        " (par " + SessionAdmin.Utilisateur?.Email + ")");
            Charger();
        }
        catch (Exception ex)
        {
            MessagesUi.Erreur(ex);
        }
    }

    private void BtnSupprimer_Click(object sender, RoutedEventArgs e)
    {
        Utilisateur u = Selection();
        if (u == null) return;
        if (EstMoi(u))
        {
            MessagesUi.Attention("Vous ne pouvez pas supprimer votre propre compte.");
            return;
        }
        if (!MessagesUi.Confirmer("Supprimer définitivement " + u.Prenom + " " + u.Nom + " ?")) return;

        try
        {
            _repo.Supprimer(u.Id);
            Logger.Info("Employé supprimé : " + u.Email + " (par " + SessionAdmin.Utilisateur?.Email + ")");
            Charger();
        }
        catch (InvalidOperationException ex)
        {
            // Employe lie a des reservations : on propose de le desactiver a la place.
            if (u.Actif && MessagesUi.Confirmer(ex.Message + "\n\nVoulez-vous plutôt désactiver ce compte ?"))
            {
                try
                {
                    _repo.ChangerActif(u.Id, false);
                    Logger.Info("Employé désactivé : " + u.Email + " (par " + SessionAdmin.Utilisateur?.Email + ")");
                    Charger();
                }
                catch (Exception ex2)
                {
                    MessagesUi.Erreur(ex2);
                }
            }
            else if (!u.Actif)
            {
                MessagesUi.Attention(ex.Message);
            }
        }
        catch (Exception ex)
        {
            MessagesUi.Erreur(ex);
        }
    }

    private void BtnImporter_Click(object sender, RoutedEventArgs e)
    {
        var dialogue = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Importer des employés (Nom;Prenom;Email;MotDePasse;Role)",
            Filter = "Fichiers CSV (*.csv)|*.csv"
        };
        if (dialogue.ShowDialog() != true) return;

        try
        {
            ImportResultat r = new ImportExportService().ImporterEmployes(dialogue.FileName);
            MessagesUi.ResultatImport(r);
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
}
