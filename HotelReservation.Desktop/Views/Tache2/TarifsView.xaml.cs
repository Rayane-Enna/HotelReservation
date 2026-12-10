using System.Windows;
using System.Windows.Controls;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;

namespace HotelReservation.Desktop.Views.Tache2;

// Proprietaire : TACHE 2
// Ecran WPF de gestion des tarifs saisonniers par type de chambre.
public partial class TarifsView : UserControl
{
    private readonly TypeChambreRepository _types = new TypeChambreRepository();
    private readonly TarifRepository _tarifs = new TarifRepository();

    private Tarif _tarifCourant;

    public TarifsView()
    {
        InitializeComponent();

        // Droits par role : suppression reservee a l'Admin.
        if (!SessionAdmin.EstAdmin)
            BtnSupprimer.Visibility = Visibility.Collapsed;

        ChargerTypes();
    }

    private void ChargerTypes()
    {
        try
        {
            var liste = _types.ListerTous();
            CboType.ItemsSource = liste;
            if (liste.Count > 0) CboType.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private TypeChambre TypeSelectionne => CboType.SelectedItem as TypeChambre;

    private void ChargerTarifs()
    {
        var type = TypeSelectionne;
        if (type == null)
        {
            DgTarifs.ItemsSource = null;
            TxtPrixBase.Text = "";
            return;
        }

        TxtPrixBase.Text = "Prix de base : " + type.PrixBase.ToString("N2") + " DH / nuit (capacité : " + type.Capacite + " pers.)";
        try
        {
            DgTarifs.ItemsSource = _tarifs.GetByType(type.Id);
            RemplirFormulaire(null);
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void RemplirFormulaire(Tarif t)
    {
        _tarifCourant = t;
        if (t == null)
        {
            TxtTitreForm.Text = "Nouveau tarif saisonnier";
            TxtLibelle.Text = "";
            DpDebut.SelectedDate = DateTime.Today;
            DpFin.SelectedDate = DateTime.Today.AddDays(7);
            TxtPrixNuit.Text = TypeSelectionne != null ? TypeSelectionne.PrixBase.ToString("0.00") : "";
        }
        else
        {
            TxtTitreForm.Text = "Modifier le tarif";
            TxtLibelle.Text = t.Libelle ?? "";
            DpDebut.SelectedDate = t.DateDebut.Date;
            DpFin.SelectedDate = t.DateFin.Date;
            TxtPrixNuit.Text = t.PrixNuit.ToString("0.00");
        }
    }

    private void CboType_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ChargerTarifs();
    }

    private void DgTarifs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DgTarifs.SelectedItem is Tarif t) RemplirFormulaire(t);
    }

    private void BtnNouveau_Click(object sender, RoutedEventArgs e)
    {
        DgTarifs.SelectedItem = null;
        RemplirFormulaire(null);
        TxtLibelle.Focus();
    }

    private void BtnEnregistrer_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var type = TypeSelectionne;
            if (type == null)
                throw new InvalidOperationException("Veuillez sélectionner un type de chambre.");
            if (!DpDebut.SelectedDate.HasValue || !DpFin.SelectedDate.HasValue)
                throw new InvalidOperationException("Les dates de début et de fin sont obligatoires.");
            if (DpFin.SelectedDate.Value.Date < DpDebut.SelectedDate.Value.Date)
                throw new InvalidOperationException("La date de fin doit être supérieure ou égale à la date de début.");
            if (!MessagesUiT2.TryParseDecimal(TxtPrixNuit.Text, out decimal prix) || prix < 0)
                throw new InvalidOperationException("Le prix par nuit doit être un nombre supérieur ou égal à 0.");

            var tarif = new Tarif
            {
                Id = _tarifCourant?.Id ?? 0,
                TypeChambreId = type.Id,
                Libelle = TxtLibelle.Text?.Trim(),
                DateDebut = DpDebut.SelectedDate.Value.Date,
                DateFin = DpFin.SelectedDate.Value.Date,
                PrixNuit = prix
            };

            if (tarif.Id == 0)
            {
                _tarifs.Ajouter(tarif);
                MessagesUiT2.Info("Tarif saisonnier ajouté.");
            }
            else
            {
                _tarifs.Modifier(tarif);
                MessagesUiT2.Info("Tarif saisonnier modifié.");
            }

            ChargerTarifs();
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

            var selection = DgTarifs.SelectedItem as Tarif ?? _tarifCourant;
            if (selection == null || selection.Id <= 0)
                throw new InvalidOperationException("Sélectionnez un tarif à supprimer.");

            if (!MessagesUiT2.Confirmer("Supprimer le tarif « " + (selection.Libelle ?? "sans libellé") + " » ?"))
                return;

            _tarifs.Supprimer(selection.Id);
            MessagesUiT2.Info("Tarif supprimé.");
            ChargerTarifs();
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }
}
