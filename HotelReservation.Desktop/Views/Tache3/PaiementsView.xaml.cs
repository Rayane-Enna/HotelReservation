using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;
using HotelReservation.Data.Services;
using Microsoft.Win32;

namespace HotelReservation.Desktop.Views.Tache3;

public partial class PaiementsView : UserControl
{
    private readonly PaiementRepository _paiements = new PaiementRepository();
    private readonly ReservationRepository _reservations = new ReservationRepository();
    private readonly ClientRepository _clients = new ClientRepository();
    private readonly EmailService _email = new EmailService();
    private int _page = 1;
    private const int Taille = 10;
    private string _tri = "DatePaiement";
    private bool _croissant;
    private PageResult<PaiementRepository.PaiementAffichage> _resultat;

    public PaiementsView()
    {
        InitializeComponent();
        Charger();
    }

    private string ModeFiltre =>
        (CboMode.SelectedItem as ComboBoxItem)?.Content?.ToString() is string m && m != "Tous" ? m : null;

    private string StatutFiltre =>
        (CboStatut.SelectedItem as ComboBoxItem)?.Content?.ToString() is string s && s != "Tous" ? s : null;

    private PaiementRepository.PaiementAffichage Selection =>
        GrdPaiements.SelectedItem as PaiementRepository.PaiementAffichage;

    private void Charger()
    {
        try
        {
            _resultat = _paiements.ListerAffichage(TxtRecherche.Text, ModeFiltre, StatutFiltre,
                null, null, _tri, _croissant, _page, Taille);
            GrdPaiements.ItemsSource = _resultat.Items;
            TxtPage.Text = "Page " + _resultat.Page + " / " + Math.Max(1, _resultat.NbPages);
            GrdPaiements.SelectedItem = null;
            TxtResume.Text = "—";
            BtnAjouter.IsEnabled = false;
            BtnRembourser.IsEnabled = false;
        }
        catch (Exception ex) { AfficherErreur(ex); }
    }

    private void GrdPaiements_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        TxtMessage.Text = "";
        var p = Selection;
        BtnAjouter.IsEnabled = p != null;
        BtnRembourser.IsEnabled = p != null && p.Statut == Constantes.StatutPaiement.Valide;
        if (p == null) { TxtResume.Text = "—"; return; }
        var r = _reservations.GetById(p.ReservationId);
        TxtResume.Text = r == null ? "—" : r.CodeReservation + " | total " +
            r.PrixTotal.ToString("0.00", CultureInfo.GetCultureInfo("fr-FR")) + " DH | payé " +
            r.TotalPaye.ToString("0.00", CultureInfo.GetCultureInfo("fr-FR")) + " DH | reste " +
            r.ResteAPayer.ToString("0.00", CultureInfo.GetCultureInfo("fr-FR")) + " DH";
    }

    private void BtnFiltrer_Click(object sender, RoutedEventArgs e) { _page = 1; Charger(); }
    private void BtnPrec_Click(object sender, RoutedEventArgs e) { if (_page > 1) { _page--; Charger(); } }
    private void BtnSuiv_Click(object sender, RoutedEventArgs e)
    {
        if (_resultat != null && _page < _resultat.NbPages) { _page++; Charger(); }
    }

    private void GrdPaiements_Sorting(object sender, DataGridSortingEventArgs e)
    {
        string colonne = e.Column.SortMemberPath;
        if (string.IsNullOrEmpty(colonne)) return;
        e.Handled = true;
        _croissant = _tri == colonne && !_croissant;
        _tri = colonne;
        _page = 1;
        Charger();
    }

    private async void BtnAjouter_Click(object sender, RoutedEventArgs e)
    {
        var selection = Selection;
        if (selection == null) return;
        var fenetre = new AjouterPaiementWindow { Owner = Window.GetWindow(this) };
        if (fenetre.ShowDialog() != true) return;

        try
        {
            var reservationAvant = _reservations.GetById(selection.ReservationId);
            bool etaitEnAttente = reservationAvant?.Statut == Constantes.StatutReservation.EnAttente;
            _paiements.Ajouter(new Paiement
            {
                ReservationId = selection.ReservationId,
                Montant = fenetre.Montant,
                Mode = fenetre.Mode,
                Statut = Constantes.StatutPaiement.Valide
            });
            TxtMessage.Text = "Paiement enregistré.";
            Charger();
            if (etaitEnAttente)
            {
                var r = _reservations.GetById(selection.ReservationId);
                var client = _clients.GetById(r.ClientId);
                if (client != null && !string.IsNullOrWhiteSpace(client.Email))
                {
                    string joint = new PdfService().GenererBonReservation(r, client);
                    string corps = "<p>Votre réservation est confirmée.</p><p>Code : <strong>" +
                                   r.CodeReservation + "</strong></p>";
                    await _email.EnvoyerAsync(client.Email, "Réservation confirmée", corps, joint);
                }
            }
        }
        catch (Exception ex) { AfficherErreur(ex); }
    }

    private void BtnRembourser_Click(object sender, RoutedEventArgs e)
    {
        var p = Selection;
        if (p == null || p.Statut != Constantes.StatutPaiement.Valide) return;
        try
        {
            _paiements.Rembourser(p.Id);
            TxtMessage.Text = "Paiement remboursé.";
            Charger();
        }
        catch (Exception ex) { AfficherErreur(ex); }
    }

    private void BtnExporter_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "Fichier CSV|*.csv", FileName = "paiements.csv" };
        if (dlg.ShowDialog() != true) return;
        try { _paiements.ExporterCsv(dlg.FileName); }
        catch (Exception ex) { AfficherErreur(ex); }
    }

    private void AfficherErreur(Exception ex)
    {
        Logger.Erreur("PaiementsView", ex);
        TxtMessage.Text = ex.Message;
        MessageBox.Show(ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
