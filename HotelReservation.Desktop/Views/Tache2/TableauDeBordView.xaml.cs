using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using HotelReservation.Data.Services;

namespace HotelReservation.Desktop.Views.Tache2;

// Proprietaire : TACHE 2
// Ecran WPF du tableau de bord : KPI, alertes, CA sur 6 mois, arrivees et departs.
public partial class TableauDeBordView : UserControl
{
    private readonly TableauDeBordService _service = new TableauDeBordService();
    private bool _initialisation = true;

    private class ElementAlerteUi
    {
        public AlerteTableauDeBord Alerte { get; set; }
        public Brush Couleur => Alerte.Severite switch
        {
            "Danger" => Brushes.Firebrick,
            "Warning" => Brushes.DarkOrange,
            _ => Brushes.SteelBlue
        };
    }

    private class BarreCaUi
    {
        public string Libelle { get; set; }
        public double LargeurBarre { get; set; }
        public string MontantTexte { get; set; }
    }

    public TableauDeBordView()
    {
        InitializeComponent();
        DpJour.SelectedDate = DateTime.Today;
        _initialisation = false;
        Charger();
    }

    private void Charger()
    {
        try
        {
            DateTime jour = (DpJour.SelectedDate ?? DateTime.Today).Date;
            TableauDeBord tb = _service.Obtenir(jour);
            var fr = CultureInfo.GetCultureInfo("fr-FR");

            // KPI
            TxtTaux.Text = tb.TauxOccupation.ToString("0.#", fr) + " %";
            TxtTauxDetail.Text = tb.ChambresOccupees + " / " + tb.ChambresHorsMaintenance + " hors maintenance";
            TxtLibres.Text = tb.ChambresLibres.ToString();
            TxtOccupees.Text = tb.ChambresOccupees.ToString();
            TxtMaintenance.Text = tb.ChambresEnMaintenance.ToString();
            TxtTotalChambres.Text = "sur " + tb.TotalChambres + " chambre(s)";
            TxtCaMois.Text = tb.ChiffreAffairesMoisEnCours.ToString("N2", fr) + " DH";

            // Alertes
            LstAlertes.ItemsSource = tb.Alertes.Select(a => new ElementAlerteUi { Alerte = a }).ToList();
            TxtDetailAlerte.Visibility = Visibility.Collapsed;
            TxtDetailAlerte.Text = "";

            // Barres CA 6 mois (largeur max 150 px)
            decimal maxCa = tb.ChiffreAffaires6Mois.Count > 0
                ? tb.ChiffreAffaires6Mois.Max(m => m.Montant) : 0m;
            var barres = new List<BarreCaUi>();
            foreach (var m in tb.ChiffreAffaires6Mois)
            {
                double largeur = maxCa <= 0 ? 0 : (double)(m.Montant / maxCa) * 150.0;
                if (m.Montant > 0 && largeur < 4) largeur = 4;
                barres.Add(new BarreCaUi
                {
                    Libelle = m.Libelle,
                    LargeurBarre = largeur,
                    MontantTexte = m.Montant.ToString("N0", fr) + " DH"
                });
            }
            IcCa6Mois.ItemsSource = barres;

            // Listes
            TxtTitreArrivees.Text = "Arrivées du jour (" + tb.ArriveesDuJour.Count + ")";
            DgArrivees.ItemsSource = tb.ArriveesDuJour;

            TxtTitreDeparts.Text = "Départs du jour (" + tb.DepartsDuJour.Count + ")";
            DgDeparts.ItemsSource = tb.DepartsDuJour;

            TxtTitreProchaines.Text = "Prochaines arrivées sur 7 jours (" + tb.ProchainesArrivees.Count + ")";
            DgProchaines.ItemsSource = tb.ProchainesArrivees;
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void BtnActualiser_Click(object sender, RoutedEventArgs e)
    {
        Charger();
    }

    private void DpJour_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_initialisation) Charger();
    }

    private void LstAlertes_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LstAlertes.SelectedItem is ElementAlerteUi item && !string.IsNullOrWhiteSpace(item.Alerte.Detail))
        {
            TxtDetailAlerte.Text = item.Alerte.Detail;
            TxtDetailAlerte.Visibility = Visibility.Visible;
        }
        else
        {
            TxtDetailAlerte.Visibility = Visibility.Collapsed;
        }
    }

    private void LstAlertes_Click(object sender, MouseButtonEventArgs e)
    {
        if (LstAlertes.SelectedItem is ElementAlerteUi item)
            MessagesUiT2.Info(item.Alerte.Detail);
    }
}
