namespace HotelReservation.Data.Models;

public class Paiement
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public decimal Montant { get; set; }
    public string Mode { get; set; }
    public string Statut { get; set; }
    public DateTime DatePaiement { get; set; }
}
