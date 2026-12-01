namespace HotelReservation.Data.Models;

public class Chambre
{
    public int Id { get; set; }
    public string Numero { get; set; }
    public int Etage { get; set; }
    public int TypeChambreId { get; set; }
    public string Statut { get; set; }

    // Champs d'affichage remplis par les jointures
    public string TypeNom { get; set; }
    public int Capacite { get; set; }
    public decimal PrixBase { get; set; }
    public string ImagePrincipale { get; set; }
}
