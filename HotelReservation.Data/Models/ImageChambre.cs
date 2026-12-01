namespace HotelReservation.Data.Models;

public class ImageChambre
{
    public int Id { get; set; }
    public int TypeChambreId { get; set; }
    public string Chemin { get; set; }
    public bool EstPrincipale { get; set; }
}
