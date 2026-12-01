namespace HotelReservation.Data.Models;

public class Reservation
{
    public int Id { get; set; }
    public string CodeReservation { get; set; }
    public int ClientId { get; set; }
    public int ChambreId { get; set; }
    public DateTime DateArrivee { get; set; }
    public DateTime DateDepart { get; set; }
    public int NbPersonnes { get; set; }
    public string Statut { get; set; }
    public decimal PrixTotal { get; set; }
    public DateTime DateCreation { get; set; }
    public int? CreeParUtilisateurId { get; set; }

    // Champs d'affichage remplis par les jointures
    public string ClientNomComplet { get; set; }
    public string ClientEmail { get; set; }
    public string ChambreNumero { get; set; }
    public string TypeNom { get; set; }
    public decimal TotalPaye { get; set; }

    public int NbNuits => (DateDepart.Date - DateArrivee.Date).Days;
    public decimal ResteAPayer => PrixTotal - TotalPaye;
}
