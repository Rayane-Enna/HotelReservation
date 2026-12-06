using System.Globalization;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;
using HotelReservation.Data.Services;
using HotelReservation.Web.Helpers;
using HotelReservation.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers;

// TACHE 3 : reservations du client connecte. Toutes les pages exigent une connexion.
[Authorize]
public class ReservationsController : Controller
{
    private readonly ReservationRepository _reservations = new ReservationRepository();
    private readonly ChambreRepository _chambres = new ChambreRepository();
    private readonly ClientRepository _clients = new ClientRepository();
    private readonly EmailService _email = new EmailService();

    private static readonly string[] FormatsDate = { "yyyy-MM-dd", "dd/MM/yyyy" };

    private Reservation ReservationDuClient(int id)
    {
        var reservation = _reservations.GetById(id);
        int clientId = User.GetClientId();
        if (reservation == null || reservation.ClientId != clientId) return null;
        return reservation;
    }

    // Passerelle vers la page de creation depuis le catalogue (/Chambres/Details).
    [HttpGet]
    public IActionResult Create(int chambreId, string arrivee, string depart, int nbPersonnes)
    {
        var chambre = _chambres.GetById(chambreId);
        if (chambre == null)
        {
            TempData["Erreur"] = "Chambre introuvable.";
            return RedirectToAction("Index", "Chambres");
        }

        DateTime? a = null, d = null;
        if (!string.IsNullOrWhiteSpace(arrivee)) a = ParseDate(arrivee);
        if (!string.IsNullOrWhiteSpace(depart)) d = ParseDate(depart);

        var modele = new CreateReservationViewModel
        {
            ChambreId = chambreId,
            ChambreNumero = chambre.Numero,
            TypeNom = chambre.TypeNom,
            Capacite = chambre.Capacite,
            NbPersonnes = nbPersonnes > 0 ? nbPersonnes : 1,
            Arrivee = a?.ToString("yyyy-MM-dd"),
            Depart = d?.ToString("yyyy-MM-dd")
        };
        if (a.HasValue && d.HasValue && d.Value > a.Value)
        {
            modele.NbNuits = (d.Value.Date - a.Value.Date).Days;
            try { modele.PrixTotal = new TarifService().CalculerPrixSejour(chambre.TypeChambreId, a.Value, d.Value); }
            catch (Exception ex) { Logger.Erreur("ReservationsController.Create (prix)", ex); }
        }
        return View(modele);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateReservationViewModel modele)
    {
        if (!ModelState.IsValid) return View(modele);

        DateTime? arrivee = ParseDate(modele.Arrivee);
        DateTime? depart = ParseDate(modele.Depart);
        if (!arrivee.HasValue || !depart.HasValue || depart.Value <= arrivee.Value)
        {
            ModelState.AddModelError(string.Empty, "La date de départ doit être postérieure à la date d'arrivée.");
            return View(modele);
        }
        if (arrivee.Value.Date < DateTime.Today)
        {
            ModelState.AddModelError(string.Empty, "La date d'arrivée ne peut pas être dans le passé.");
            return View(modele);
        }

        int clientId = User.GetClientId();
        if (clientId <= 0) return Challenge();

        try
        {
            int id = _reservations.Creer(new Reservation
            {
                ClientId = clientId,
                ChambreId = modele.ChambreId,
                DateArrivee = arrivee.Value,
                DateDepart = depart.Value,
                NbPersonnes = modele.NbPersonnes,
                CreeParUtilisateurId = null
            });

            var reservation = _reservations.GetById(id);
            var client = _clients.GetById(clientId);
            if (client != null && !string.IsNullOrWhiteSpace(client.Email))
            {
                await _email.EnvoyerAsync(client.Email,
                    "Demande de réservation reçue",
                    CorpsEmail(reservation, "Votre demande de réservation a bien été enregistrée."));
            }

            TempData["Message"] = "Votre demande de réservation est enregistrée. Code : " + reservation.CodeReservation;
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex)
        {
            Logger.Erreur("ReservationsController.Create", ex);
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(modele);
        }
    }

    [HttpGet]
    public IActionResult MesReservations(string statut, int page = 1)
    {
        var resultat = _reservations.Lister(null, statut, null, null, User.GetClientId(),
            "DateCreation", false, page, 5);
        return View(new MesReservationsViewModel { Resultat = resultat, Statut = statut });
    }

    [HttpGet]
    public IActionResult Details(int id)
    {
        var reservation = ReservationDuClient(id);
        if (reservation == null) return NotFound();

        ViewBag.QrCode = "data:image/png;base64," +
            Convert.ToBase64String(new QrCodeService().GenererPng(reservation.CodeReservation));
        ViewBag.PeutAnnuler = reservation.Statut == Constantes.StatutReservation.EnAttente ||
                              reservation.Statut == Constantes.StatutReservation.Confirmee;
        ViewBag.AnnulationAutorisee = reservation.DateArrivee > DateTime.Now.AddHours(24);
        return View(reservation);
    }

    [HttpGet]
    public IActionResult Bon(int id)
    {
        var reservation = ReservationDuClient(id);
        if (reservation == null) return NotFound();
        var client = _clients.GetById(reservation.ClientId);
        if (client == null) return NotFound();

        string chemin = new PdfService().GenererBonReservation(reservation, client);
        byte[] octets = System.IO.File.ReadAllBytes(chemin);
        return File(octets, "application/pdf", "bon_" + reservation.CodeReservation + ".pdf");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Annuler(int id)
    {
        var reservation = ReservationDuClient(id);
        if (reservation == null) return NotFound();
        if (reservation.DateArrivee <= DateTime.Now.AddHours(24))
        {
            TempData["Erreur"] = "L'annulation n'est possible que plus de 24 h avant l'arrivée.";
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            _reservations.Annuler(id);
            var client = _clients.GetById(reservation.ClientId);
            if (client != null && !string.IsNullOrWhiteSpace(client.Email))
                await _email.EnvoyerAsync(client.Email, "Réservation annulée",
                    CorpsEmail(reservation, "Votre réservation a bien été annulée."));
            TempData["Message"] = "La réservation " + reservation.CodeReservation + " a été annulée.";
        }
        catch (Exception ex)
        {
            Logger.Erreur("ReservationsController.Annuler", ex);
            TempData["Erreur"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private static DateTime? ParseDate(string texte)
    {
        if (string.IsNullOrWhiteSpace(texte)) return null;
        return DateTime.TryParseExact(texte.Trim(), FormatsDate, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var d) ? d : null;
    }

    private static string CorpsEmail(Reservation r, string message)
    {
        return "<p>" + message + "</p><p>Code : <strong>" + r.CodeReservation + "</strong></p>" +
               "<p>Chambre : " + r.ChambreNumero + " (" + r.TypeNom + ")</p>" +
               "<p>Du " + r.DateArrivee.ToString("dd/MM/yyyy") + " au " + r.DateDepart.ToString("dd/MM/yyyy") + "</p>" +
               "<p>Prix total : " + r.PrixTotal.ToString("0.00", CultureInfo.GetCultureInfo("fr-FR")) + " DH</p>";
    }
}
