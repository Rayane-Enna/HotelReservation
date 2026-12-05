using System.Windows;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;
using HotelReservation.Data.Services;

namespace HotelReservation.Desktop.Views.Tache3;

public partial class NouvelleReservationWindow : Window
{
    public string CodeReservation { get; private set; }

    private readonly ClientRepository _clients = new ClientRepository();
    private readonly ChambreRepository _chambres = new ChambreRepository();
    private readonly ReservationRepository _reservations = new ReservationRepository();

    public class ChambreChoix
    {
        public int ChambreId { get; set; }
        public int TypeChambreId { get; set; }
        public string Numero { get; set; }
        public string TypeNom { get; set; }
        public int Capacite { get; set; }
        public decimal PrixSejour { get; set; }
    }

    public NouvelleReservationWindow()
    {
        InitializeComponent();
        DpArrivee.SelectedDate = DateTime.Today.AddDays(1);
        DpDepart.SelectedDate = DateTime.Today.AddDays(3);
    }

    private void BtnRechercherClient_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            LstClients.ItemsSource = _clients.Rechercher(TxtClient.Text);
        }
        catch (Exception ex)
        {
            TxtMessage.Text = ex.Message;
        }
    }

    private void BtnChercher_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!int.TryParse(TxtPersonnes.Text, out int nb) || nb < 1)
                throw new InvalidOperationException("Le nombre de personnes doit être au moins 1.");
            if (!DpArrivee.SelectedDate.HasValue || !DpDepart.SelectedDate.HasValue ||
                DpDepart.SelectedDate.Value <= DpArrivee.SelectedDate.Value)
                throw new InvalidOperationException("Vérifiez les dates (départ après arrivée).");

            string type = (CboType.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString();

            var chambres = _chambres.GetChambresLibres(
                DpArrivee.SelectedDate.Value, DpDepart.SelectedDate.Value, null, nb);
            if (!string.IsNullOrEmpty(type) && type != "Tous")
                chambres = chambres.Where(c => c.TypeNom == type).ToList();

            var choix = new List<ChambreChoix>();
            foreach (var c in chambres)
            {
                decimal prix = 0;
                try { prix = new TarifService().CalculerPrixSejour(c.TypeChambreId, DpArrivee.SelectedDate.Value, DpDepart.SelectedDate.Value); }
                catch { /* le prix est affiché quand la tâche 2 est implémentée */ }
                choix.Add(new ChambreChoix
                {
                    ChambreId = c.Id,
                    TypeChambreId = c.TypeChambreId,
                    Numero = c.Numero,
                    TypeNom = c.TypeNom,
                    Capacite = c.Capacite,
                    PrixSejour = prix
                });
            }
            GrdChambres.ItemsSource = choix.OrderBy(x => x.PrixSejour).ToList();
            if (choix.Count == 0) TxtMessage.Text = "Aucune chambre disponible pour ces dates.";
            else TxtMessage.Text = "";
        }
        catch (Exception ex)
        {
            TxtMessage.Text = ex.Message;
        }
    }

    private void BtnEnregistrer_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!(LstClients.SelectedItem is Client client))
                throw new InvalidOperationException("Sélectionnez un client.");
            if (!(GrdChambres.SelectedItem is ChambreChoix chambre))
                throw new InvalidOperationException("Sélectionnez une chambre.");
            if (!int.TryParse(TxtPersonnes.Text, out int nb) || nb < 1)
                throw new InvalidOperationException("Le nombre de personnes doit être au moins 1.");

            int id = _reservations.Creer(new Reservation
            {
                ClientId = client.Id,
                ChambreId = chambre.ChambreId,
                DateArrivee = DpArrivee.SelectedDate.Value,
                DateDepart = DpDepart.SelectedDate.Value,
                NbPersonnes = nb,
                CreeParUtilisateurId = HotelReservation.Desktop.SessionAdmin.Utilisateur?.Id
            });
            CodeReservation = _reservations.GetById(id).CodeReservation;
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            TxtMessage.Text = ex.Message;
            MessageBox.Show(ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
