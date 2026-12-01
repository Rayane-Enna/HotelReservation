namespace HotelReservation.Data.Models;

public class Utilisateur
{
    public int Id { get; set; }
    public string Nom { get; set; }
    public string Prenom { get; set; }
    public string Email { get; set; }
    public string MotDePasseHash { get; set; }
    public string Role { get; set; }
    public bool Actif { get; set; }
    public DateTime DateCreation { get; set; }
}
