namespace HotelReservation.Data.Models;

public class Indisponibilite
{
    public int Id { get; set; }
    public int ChambreId { get; set; }
    public DateTime DateDebut { get; set; }
    public DateTime DateFin { get; set; }
    public string Motif { get; set; }
}
