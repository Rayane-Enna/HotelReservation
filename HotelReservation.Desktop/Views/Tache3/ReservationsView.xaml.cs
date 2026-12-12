using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;
using HotelReservation.Data.Services;
using Microsoft.Win32;

namespace HotelReservation.Desktop.Views.Tache3;

public partial class ReservationsView : UserControl
{
    private readonly ReservationRepository _reservations = new ReservationRepository();
    private readonly PaiementRepository _paiements = new PaiementRepository();
    private readonly ClientRepository _clients = new ClientRepository();
    private readonly EmailService _email = new EmailService();
    private int _page = 1;
    private const int Taille = 10;
    private string _tri = "DateCreation";
    private bool _croissant;
    private PageResult<Reservation> _resultat;

    public ReservationsView()
    {
        InitializeComponent();
        Charger();
    }

    private string StatutFiltre =>
        (CboStatut.SelectedItem as ComboBoxItem)?.Content?.ToString() is string s && s != "Tous" ? s : null;

    private void Charger()
    {
        try
        {
            _resultat = _reservations.Lister(TxtRecherche.Text, StatutFiltre,
                DtDu.SelectedDate, DtAu.SelectedDate, null, _tri, _croissant, _page, Taille);
            GrdReservations.ItemsSource = _resultat.Items;
            TxtPage.Text = "Page " + _resultat.Page + " / " + Math.Max(1, _resultat.NbPages);
            TxtTotal.Text = _resultat.Total + " réservation(s)";
            GrdReservations.SelectedItem = null;
            MettreAJourBoutons();
        }
        catch (Exception ex)
        {
            AfficherErreur(ex);
        }
    }

    private Reservation Selection => GrdReservations.SelectedItem as Reservation;

    private void MettreAJourBoutons()
    {
        var r = Selection;
        bool existe = r != null;
        bool attente = existe && r.Statut == Constantes.StatutReservation.EnAttente;
        bool confirme = existe && r.Statut == Constantes.StatutReservation.Confirmee;
        BtnConfirmer.IsEnabled = attente;
        BtnTerminer.IsEnabled = confirme && r.DateDepart.Date <= DateTime.Today;
        BtnAnnuler.IsEnabled = attente || confirme;
        BtnBonPdf.IsEnabled = existe;
        BtnEmail.IsEnabled = existe;
        BtnAjouterPaiement.IsEnabled = existe &&
            r.Statut != Constantes.StatutReservation.Annulee &&
            r.Statut != Constantes.StatutReservation.Terminee;
    }

    private void GrdReservations_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        TxtMessage.Text = "";
        MettreAJourBoutons();
    }

    private void BtnFiltrer_Click(object sender, RoutedEventArgs e)
    {
        _page = 1;
        Charger();
    }

    private void BtnPrec_Click(object sender, RoutedEventArgs e)
    {
        if (_page > 1) { _page--; Charger(); }
    }

    private void BtnSuiv_Click(object sender, RoutedEventArgs e)
    {
        if (_resultat != null && _page < _resultat.NbPages) { _page++; Charger(); }
    }

    private void GrdReservations_Sorting(object sender, DataGridSortingEventArgs e)
    {
        string colonne = e.Column.SortMemberPath;
        if (string.IsNullOrEmpty(colonne)) return;
        e.Handled = true;
        _croissant = _tri == colonne && !_croissant;
        _tri = colonne;
        _page = 1;
        Charger();
    }

    private void BtnNouvelle_Click(object sender, RoutedEventArgs e)
    {
        var fenetre = new NouvelleReservationWindow();
        if (fenetre.ShowDialog() == true)
        {
            TxtMessage.Text = "Réservation enregistrée : " + fenetre.CodeReservation;
            Charger();
        }
    }

    private async void BtnAjouterPaiement_Click(object sender, RoutedEventArgs e)
    {
        var r = Selection;
        if (r == null) return;

        var fenetre = new AjouterPaiementWindow { Owner = Window.GetWindow(this) };
        if (fenetre.ShowDialog() != true) return;

        try
        {
            bool etaitEnAttente = r.Statut == Constantes.StatutReservation.EnAttente;
            _paiements.Ajouter(new Paiement
            {
                ReservationId = r.Id,
                Montant = fenetre.Montant,
                Mode = fenetre.Mode,
                Statut = Constantes.StatutPaiement.Valide
            });
            TxtMessage.Text = "Paiement ajouté.";
            Charger();

            if (etaitEnAttente)
            {
                var courant = _reservations.GetById(r.Id);
                await EnvoyerEmailAsync(courant, "Réservation confirmée",
                    "Votre réservation est confirmée.", true);
            }
        }
        catch (Exception ex) { AfficherErreur(ex); }
    }

    private void BtnConfirmer_Click(object sender, RoutedEventArgs e)
    {
        var r = Selection;
        if (r == null) return;
        try
        {
            _reservations.ChangerStatut(r.Id, Constantes.StatutReservation.Confirmee);
            TxtMessage.Text = "Réservation confirmée.";
            Charger();
            _ = EnvoyerEmailAsync(_reservations.GetById(r.Id), "Réservation confirmée",
                "Votre réservation est confirmée.", true);
        }
        catch (Exception ex) { AfficherErreur(ex); }
    }

    private void BtnTerminer_Click(object sender, RoutedEventArgs e)
    {
        var r = Selection;
        if (r == null) return;
        try
        {
            _reservations.ChangerStatut(r.Id, Constantes.StatutReservation.Terminee);
            TxtMessage.Text = "Réservation terminée.";
            Charger();
        }
        catch (Exception ex) { AfficherErreur(ex); }
    }

    private void BtnAnnuler_Click(object sender, RoutedEventArgs e)
    {
        var r = Selection;
        if (r == null) return;
        if (MessageBox.Show("Annuler la réservation " + r.CodeReservation + " ? Les paiements seront remboursés.",
                "Confirmation", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try
        {
            _reservations.Annuler(r.Id);
            TxtMessage.Text = "Réservation annulée.";
            Charger();
            _ = EnvoyerEmailAsync(r, "Réservation annulée", "Votre réservation a été annulée.", false);
        }
        catch (Exception ex) { AfficherErreur(ex); }
    }

    private void BtnBonPdf_Click(object sender, RoutedEventArgs e)
    {
        var r = Selection;
        if (r == null) return;
        try
        {
            string chemin = GenererPdf(r);
            Process.Start(new ProcessStartInfo(chemin) { UseShellExecute = true });
        }
        catch (Exception ex) { AfficherErreur(ex); }
    }

    private async void BtnEmail_Click(object sender, RoutedEventArgs e)
    {
        var r = Selection;
        if (r == null) return;
        await EnvoyerEmailAsync(r, "Réservation confirmée", "Votre réservation est confirmée.", true);
        TxtMessage.Text = "E-mail envoyé (ou erreur journalisée).";
    }

    private void BtnExporter_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Filter = "Fichier CSV|*.csv",
            FileName = "reservations.csv"
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            _reservations.ExporterCsv(dlg.FileName);
            TxtMessage.Text = "Export terminé.";
        }
        catch (Exception ex) { AfficherErreur(ex); }
    }

    private string GenererPdf(Reservation r)
    {
        var client = _clients.GetById(r.ClientId);
        if (client == null) throw new InvalidOperationException("Client introuvable.");
        return new PdfService().GenererBonReservation(r, client);
    }

    private async Task EnvoyerEmailAsync(Reservation r, string sujet, string message, bool avecPdf)
    {
        if (r == null) return;
        var client = _clients.GetById(r.ClientId);
        if (client == null || string.IsNullOrWhiteSpace(client.Email)) return;
        string joint = avecPdf ? GenererPdf(r) : null;
        string corps = "<p>" + message + "</p><p>Code : <strong>" + r.CodeReservation + "</strong></p>" +
                       "<p>Chambre " + r.ChambreNumero + " du " + r.DateArrivee.ToString("dd/MM/yyyy") +
                       " au " + r.DateDepart.ToString("dd/MM/yyyy") + "</p>" +
                       "<p>Prix total : " + r.PrixTotal.ToString("0.00", CultureInfo.GetCultureInfo("fr-FR")) + " DH</p>";
        await _email.EnvoyerAsync(client.Email, sujet, corps, joint);
    }

    private void AfficherErreur(Exception ex)
    {
        Logger.Erreur("ReservationsView", ex);
        TxtMessage.Text = ex.Message;
        MessageBox.Show(ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
