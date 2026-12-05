using System.Net;
using System.Net.Mail;
using System.Text.Json;
using HotelReservation.Data.Common;

namespace HotelReservation.Data.Services;

// Proprietaire : TACHE 3
// Configuration SMTP : valeurs de test, aucun vrai mot de passe dans le depot.
// Un fichier email.json (non versionne) peut remplacer ces valeurs au demarrage :
// { "Serveur": "...", "Port": 2525, "Ssl": false, "Utilisateur": "...",
//   "MotDePasse": "...", "Expediteur": "...", "NomExpediteur": "..." }
public static class EmailConfig
{
    public static string Serveur { get; set; } = "sandbox.smtp.mailtrap.io";
    public static int Port { get; set; } = 2525;
    public static bool Ssl { get; set; }
    public static string Utilisateur { get; set; } = "";
    public static string MotDePasse { get; set; } = "";
    public static string Expediteur { get; set; } = "hotel@exemple.ma";
    public static string NomExpediteur { get; set; } = "Hotel";

    public static void Charger(string cheminJson)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(cheminJson) || !File.Exists(cheminJson)) return;
            using var doc = JsonDocument.Parse(File.ReadAllText(cheminJson));
            var r = doc.RootElement;
            if (r.TryGetProperty("Serveur", out var v)) Serveur = v.GetString() ?? Serveur;
            if (r.TryGetProperty("Port", out v)) Port = v.GetInt32();
            if (r.TryGetProperty("Ssl", out v)) Ssl = v.GetBoolean();
            if (r.TryGetProperty("Utilisateur", out v)) Utilisateur = v.GetString() ?? Utilisateur;
            if (r.TryGetProperty("MotDePasse", out v)) MotDePasse = v.GetString() ?? MotDePasse;
            if (r.TryGetProperty("Expediteur", out v)) Expediteur = v.GetString() ?? Expediteur;
            if (r.TryGetProperty("NomExpediteur", out v)) NomExpediteur = v.GetString() ?? NomExpediteur;
        }
        catch (Exception ex)
        {
            Logger.Erreur("EmailConfig.Charger", ex);
        }
    }
}

// Proprietaire : TACHE 3
// Envoi d'e-mails asynchrone. Une erreur SMTP est loggee mais ne fait jamais echouer la reservation.
public class EmailService
{
    public async Task EnvoyerAsync(string destinataire, string sujet, string corpsHtml, string cheminPieceJointe = null)
    {
        if (string.IsNullOrWhiteSpace(destinataire)) return;
        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(EmailConfig.Expediteur, EmailConfig.NomExpediteur),
                Subject = sujet ?? "",
                Body = corpsHtml ?? "",
                IsBodyHtml = true
            };
            message.To.Add(destinataire.Trim());
            if (!string.IsNullOrWhiteSpace(cheminPieceJointe) && File.Exists(cheminPieceJointe))
                message.Attachments.Add(new Attachment(cheminPieceJointe));

            using var client = new SmtpClient(EmailConfig.Serveur, EmailConfig.Port)
            {
                EnableSsl = EmailConfig.Ssl,
                Timeout = 10000
            };
            if (!string.IsNullOrWhiteSpace(EmailConfig.Utilisateur))
                client.Credentials = new NetworkCredential(EmailConfig.Utilisateur, EmailConfig.MotDePasse);
            else
                client.UseDefaultCredentials = false;

            await client.SendMailAsync(message).ConfigureAwait(false);
            Logger.Info("E-mail envoye a " + destinataire + " : " + sujet);
        }
        catch (Exception ex)
        {
            Logger.Erreur("Echec envoi e-mail a " + destinataire + " : " + sujet, ex);
        }
    }
}
