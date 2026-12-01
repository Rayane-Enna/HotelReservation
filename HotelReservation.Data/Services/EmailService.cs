namespace HotelReservation.Data.Services;

// Proprietaire : TACHE 3
// Envoi d'e-mails asynchrone.
public class EmailService
{
    // TODO Tache 3 : remplacer le corps provisoire par la vraie implementation (signature a ne pas changer).
    public Task EnvoyerAsync(string destinataire, string sujet, string corpsHtml, string cheminPieceJointe = null)
    {
        return Task.CompletedTask;
    }
}
