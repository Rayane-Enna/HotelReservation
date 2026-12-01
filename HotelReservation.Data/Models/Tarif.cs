namespace HotelReservation.Data.Models;

public class Tarif
{
    public int Id { get; set; }
    public int TypeChambreId { get; set; }
    public DateTime DateDebut { get; set; }
    public DateTime DateFin { get; set; }
    public decimal PrixNuit { get; set; }
    public string Libelle { get; set; }
}
