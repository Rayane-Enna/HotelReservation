using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;
using Microsoft.Win32;

namespace HotelReservation.Desktop.Views.Tache2;

// Proprietaire : TACHE 2
// Ecran WPF de gestion des chambres, indisponibilites et import/export CSV.
public partial class ChambresView : UserControl
{
    private const int TaillePage = 10;

    private readonly ChambreRepository _chambres = new ChambreRepository();
    private readonly TypeChambreRepository _types = new TypeChambreRepository();
    private readonly IndisponibiliteRepository _indisp = new IndisponibiliteRepository();

    private bool _initialisation = true;
    private int _page = 1;
    private int _nbPages = 1;
    private string _colonneTri = "Numero";
    private bool _croissant = true;
    private Chambre _chambreCourante;

    private class ChoixFiltre
    {
        public string Libelle { get; set; }
        public int? Valeur { get; set; }
        public override string ToString() => Libelle;
    }

    public ChambresView()
    {
        InitializeComponent();

        // Droits par role : suppression et import CSV reserves a l'Admin.
        if (!SessionAdmin.EstAdmin)
        {
            BtnSupprimer.Visibility = Visibility.Collapsed;
            BtnImporterCsv.Visibility = Visibility.Collapsed;
        }

        DpIndispDebut.SelectedDate = DateTime.Today;
        DpIndispFin.SelectedDate = DateTime.Today.AddDays(2);

        ChargerFiltresEtTypes();
        _initialisation = false;

        ChargerListe();
        MettreAJourZoneIndisp();
    }

    private void ChargerFiltresEtTypes()
    {
        try
        {
            int? typeSelectionne = (CboFiltreType.SelectedItem as ChoixFiltre)?.Valeur;
            int? etageSelectionne = (CboFiltreEtage.SelectedItem as ChoixFiltre)?.Valeur;

            var types = _types.ListerTous();
            CboTypeForm.ItemsSource = types;
            if (types.Count > 0 && CboTypeForm.SelectedIndex < 0) CboTypeForm.SelectedIndex = 0;

            var choixTypes = new List<ChoixFiltre> { new ChoixFiltre { Libelle = "Tous", Valeur = null } };
            foreach (var t in types) choixTypes.Add(new ChoixFiltre { Libelle = t.Nom, Valeur = t.Id });
            CboFiltreType.ItemsSource = choixTypes;
            CboFiltreType.SelectedItem = choixTypes.FirstOrDefault(x => x.Valeur == typeSelectionne) ?? choixTypes[0];

            var etages = _chambres.ListerEtages();
            var choixEtages = new List<ChoixFiltre> { new ChoixFiltre { Libelle = "Tous", Valeur = null } };
            foreach (int et in etages) choixEtages.Add(new ChoixFiltre { Libelle = et.ToString(), Valeur = et });
            CboFiltreEtage.ItemsSource = choixEtages;
            CboFiltreEtage.SelectedItem = choixEtages.FirstOrDefault(x => x.Valeur == etageSelectionne) ?? choixEtages[0];
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private string StatutFiltre()
    {
        string s = (CboFiltreStatut.SelectedItem as ComboBoxItem)?.Content?.ToString();
        return string.IsNullOrWhiteSpace(s) || s == "Tous" ? null : s;
    }

    private void ChargerListe(int? selectionnerId = null)
    {
        try
        {
            int? typeId = (CboFiltreType.SelectedItem as ChoixFiltre)?.Valeur;
            int? etage = (CboFiltreEtage.SelectedItem as ChoixFiltre)?.Valeur;
            string statut = StatutFiltre();

            var res = _chambres.Lister(TxtRecherche.Text, typeId, statut, etage,
                _colonneTri, _croissant, _page, TaillePage);

            _nbPages = Math.Max(1, res.NbPages);
            if (_page > _nbPages)
            {
                _page = _nbPages;
                res = _chambres.Lister(TxtRecherche.Text, typeId, statut, etage,
                    _colonneTri, _croissant, _page, TaillePage);
            }

            DgChambres.ItemsSource = res.Items;
            TxtPage.Text = "Page " + _page + " / " + _nbPages + " (" + res.Total + " chambre(s))";
            BtnPrecedent.IsEnabled = _page > 1;
            BtnSuivant.IsEnabled = _page < _nbPages;

            if (selectionnerId.HasValue)
            {
                var cible = res.Items.FirstOrDefault(c => c.Id == selectionnerId.Value);
                if (cible != null) DgChambres.SelectedItem = cible;
            }
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void RemplirFormulaire(Chambre c)
    {
        _chambreCourante = c;
        if (c == null)
        {
            TxtTitreForm.Text = "Nouvelle chambre";
            TxtNumero.Text = "";
            TxtEtage.Text = "1";
            if (CboTypeForm.Items.Count > 0) CboTypeForm.SelectedIndex = 0;
            SelectionnerStatutForm(Constantes.StatutChambre.Disponible);
            DgIndisp.ItemsSource = null;
        }
        else
        {
            TxtTitreForm.Text = "Modifier la chambre " + c.Numero;
            TxtNumero.Text = c.Numero;
            TxtEtage.Text = c.Etage.ToString();
            if (CboTypeForm.ItemsSource is IEnumerable<TypeChambre> types)
                CboTypeForm.SelectedItem = types.FirstOrDefault(t => t.Id == c.TypeChambreId);
            SelectionnerStatutForm(c.Statut);
            ChargerIndisponibilites(c.Id);
        }
        MettreAJourZoneIndisp();
    }

    private void SelectionnerStatutForm(string statut)
    {
        foreach (ComboBoxItem item in CboStatutForm.Items)
        {
            if (string.Equals(item.Content?.ToString(), statut, StringComparison.OrdinalIgnoreCase))
            {
                CboStatutForm.SelectedItem = item;
                return;
            }
        }
        if (CboStatutForm.Items.Count > 0) CboStatutForm.SelectedIndex = 0;
    }

    private void ChargerIndisponibilites(int chambreId)
    {
        try
        {
            var liste = _indisp.GetByChambre(chambreId);
            DgIndisp.ItemsSource = liste;
            TxtInfoIndisp.Text = liste.Count == 0
                ? "Aucune période d'indisponibilité pour la chambre " + _chambreCourante?.Numero + "."
                : liste.Count + " période(s) enregistrée(s) pour la chambre " + _chambreCourante?.Numero + ".";
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void MettreAJourZoneIndisp()
    {
        bool aChambre = _chambreCourante != null && _chambreCourante.Id > 0;
        BtnAjouterIndisp.IsEnabled = aChambre;
        BtnSupprimerIndisp.IsEnabled = aChambre;
        if (!aChambre)
            TxtInfoIndisp.Text = "Sélectionnez une chambre pour gérer ses périodes de blocage.";
    }

    private void Filtre_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initialisation) return;
        _page = 1;
        ChargerListe();
    }

    private void BtnFiltrer_Click(object sender, RoutedEventArgs e)
    {
        _page = 1;
        ChargerListe();
    }

    private void TxtRecherche_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            _page = 1;
            ChargerListe();
        }
    }

    private void BtnReinitialiserFiltres_Click(object sender, RoutedEventArgs e)
    {
        _initialisation = true;
        TxtRecherche.Text = "";
        if (CboFiltreType.Items.Count > 0) CboFiltreType.SelectedIndex = 0;
        if (CboFiltreStatut.Items.Count > 0) CboFiltreStatut.SelectedIndex = 0;
        if (CboFiltreEtage.Items.Count > 0) CboFiltreEtage.SelectedIndex = 0;
        _colonneTri = "Numero";
        _croissant = true;
        _page = 1;
        _initialisation = false;
        ChargerListe();
    }

    private void DgChambres_Sorting(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        string col = e.Column.SortMemberPath;
        if (string.IsNullOrWhiteSpace(col)) return;

        if (string.Equals(_colonneTri, col, StringComparison.OrdinalIgnoreCase))
            _croissant = !_croissant;
        else
        {
            _colonneTri = col;
            _croissant = true;
        }
        e.Column.SortDirection = _croissant ? ListSortDirection.Ascending : ListSortDirection.Descending;
        _page = 1;
        ChargerListe();
    }

    private void DgChambres_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DgChambres.SelectedItem is Chambre c) RemplirFormulaire(c);
    }

    private void BtnPrecedent_Click(object sender, RoutedEventArgs e)
    {
        if (_page > 1) { _page--; ChargerListe(); }
    }

    private void BtnSuivant_Click(object sender, RoutedEventArgs e)
    {
        if (_page < _nbPages) { _page++; ChargerListe(); }
    }

    private void BtnNouvelle_Click(object sender, RoutedEventArgs e)
    {
        DgChambres.SelectedItem = null;
        RemplirFormulaire(null);
        TxtNumero.Focus();
    }

    private void BtnEnregistrer_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(TxtNumero.Text))
                throw new InvalidOperationException("Le numéro de chambre est obligatoire.");
            if (!int.TryParse(TxtEtage.Text.Trim(), out int etage))
                throw new InvalidOperationException("L'étage doit être un nombre entier.");
            if (!(CboTypeForm.SelectedItem is TypeChambre type))
                throw new InvalidOperationException("Sélectionnez un type de chambre.");
            string statut = (CboStatutForm.SelectedItem as ComboBoxItem)?.Content?.ToString()
                            ?? Constantes.StatutChambre.Disponible;

            var chambre = new Chambre
            {
                Id = _chambreCourante?.Id ?? 0,
                Numero = TxtNumero.Text.Trim(),
                Etage = etage,
                TypeChambreId = type.Id,
                Statut = statut
            };

            int idCible;
            if (chambre.Id == 0)
            {
                idCible = _chambres.Ajouter(chambre);
                MessagesUiT2.Info("Chambre ajoutée.");
            }
            else
            {
                _chambres.Modifier(chambre);
                idCible = chambre.Id;
                MessagesUiT2.Info("Chambre modifiée.");
            }

            _initialisation = true;
            ChargerFiltresEtTypes();
            _initialisation = false;
            ChargerListe(idCible);
            var recharge = _chambres.GetById(idCible);
            if (recharge != null) RemplirFormulaire(recharge);
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void BtnSupprimer_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!SessionAdmin.EstAdmin)
                throw new InvalidOperationException("Action réservée à l'administrateur.");

            var selection = DgChambres.SelectedItem as Chambre ?? _chambreCourante;
            if (selection == null || selection.Id <= 0)
                throw new InvalidOperationException("Sélectionnez une chambre à supprimer.");

            if (!MessagesUiT2.Confirmer("Supprimer la chambre " + selection.Numero + " ?"))
                return;

            _chambres.Supprimer(selection.Id);
            MessagesUiT2.Info("Chambre supprimée.");
            RemplirFormulaire(null);

            _initialisation = true;
            ChargerFiltresEtTypes();
            _initialisation = false;
            ChargerListe();
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void BtnStatutRapide_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var selection = DgChambres.SelectedItem as Chambre ?? _chambreCourante;
            if (selection == null || selection.Id <= 0)
                throw new InvalidOperationException("Sélectionnez d'abord une chambre.");

            string nouveauStatut = ((Button)sender).Tag?.ToString();
            _chambres.ChangerStatut(selection.Id, nouveauStatut);
            ChargerListe(selection.Id);
            var recharge = _chambres.GetById(selection.Id);
            if (recharge != null) RemplirFormulaire(recharge);
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void BtnAjouterIndisp_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_chambreCourante == null || _chambreCourante.Id <= 0)
                throw new InvalidOperationException("Sélectionnez d'abord une chambre.");
            if (!DpIndispDebut.SelectedDate.HasValue || !DpIndispFin.SelectedDate.HasValue)
                throw new InvalidOperationException("Les dates de début et de fin sont obligatoires.");
            if (DpIndispFin.SelectedDate.Value.Date < DpIndispDebut.SelectedDate.Value.Date)
                throw new InvalidOperationException("La date de fin doit être supérieure ou égale à la date de début.");

            _indisp.Ajouter(new Indisponibilite
            {
                ChambreId = _chambreCourante.Id,
                DateDebut = DpIndispDebut.SelectedDate.Value.Date,
                DateFin = DpIndispFin.SelectedDate.Value.Date,
                Motif = TxtIndispMotif.Text?.Trim()
            });

            TxtIndispMotif.Text = "";
            ChargerIndisponibilites(_chambreCourante.Id);
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void BtnSupprimerIndisp_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_chambreCourante == null || !(DgIndisp.SelectedItem is Indisponibilite ind))
                throw new InvalidOperationException("Sélectionnez une période d'indisponibilité à supprimer.");

            if (!MessagesUiT2.Confirmer("Supprimer cette période d'indisponibilité ?"))
                return;

            _indisp.Supprimer(ind.Id);
            ChargerIndisponibilites(_chambreCourante.Id);
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void BtnExporterCsv_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dlg = new SaveFileDialog
            {
                Title = "Exporter les chambres en CSV",
                Filter = "Fichiers CSV (*.csv)|*.csv",
                FileName = "chambres_" + DateTime.Today.ToString("yyyy-MM-dd") + ".csv"
            };
            if (dlg.ShowDialog() != true) return;

            _chambres.ExporterCsv(dlg.FileName);
            MessagesUiT2.Info("Export CSV terminé.");
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void BtnImporterCsv_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!SessionAdmin.EstAdmin)
                throw new InvalidOperationException("L'import CSV est réservé à l'administrateur.");

            var dlg = new OpenFileDialog
            {
                Title = "Importer des chambres depuis un CSV",
                Filter = "Fichiers CSV (*.csv)|*.csv|Tous les fichiers (*.*)|*.*"
            };
            if (dlg.ShowDialog() != true) return;

            var resultat = _chambres.ImporterCsv(dlg.FileName);
            MessagesUiT2.ResultatImport(resultat);

            _initialisation = true;
            ChargerFiltresEtTypes();
            _initialisation = false;
            _page = 1;
            ChargerListe();
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }
}
