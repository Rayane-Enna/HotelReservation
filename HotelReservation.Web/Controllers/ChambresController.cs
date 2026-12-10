using System.Globalization;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;
using HotelReservation.Data.Services;
using HotelReservation.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers;

// Proprietaire : TACHE 2
// Catalogue public, recherche de disponibilite et fiche detail d'une chambre.
public class ChambresController : Controller
{
    private const int TaillePage = 6;
    private static readonly string[] FormatsDate = { "yyyy-MM-dd", "dd/MM/yyyy" };

    private readonly ChambreRepository _chambres = new ChambreRepository();
    private readonly TypeChambreRepository _types = new TypeChambreRepository();
    private readonly TarifRepository _tarifs = new TarifRepository();
    private readonly TarifService _tarifService = new TarifService();

    [HttpGet]
    public IActionResult Index(string arrivee, string depart, int? nbPersonnes,
        int? typeId, decimal? prixMax, string tri = "prix_asc", int page = 1)
    {
        var modele = new ChambresIndexViewModel
        {
            Arrivee = arrivee?.Trim(),
            Depart = depart?.Trim(),
            NbPersonnes = nbPersonnes ?? 1,
            TypeId = typeId,
            PrixMax = prixMax,
            Tri = string.IsNullOrWhiteSpace(tri) ? "prix_asc" : tri.Trim()
        };

        try
        {
            modele.Types = _types.ListerTous();

            // Controles de saisie
            if (nbPersonnes.HasValue && nbPersonnes.Value < 1)
            {
                modele.MessageErreur = "Le nombre de personnes doit être au moins 1.";
                modele.Resultat = new PageResult<ChambreCatalogueItemViewModel> { Page = 1, Taille = TaillePage };
                return View(modele);
            }

            if (prixMax.HasValue && prixMax.Value < 0)
            {
                modele.MessageErreur = "Le prix maximum doit être positif ou nul.";
                modele.Resultat = new PageResult<ChambreCatalogueItemViewModel> { Page = 1, Taille = TaillePage };
                return View(modele);
            }

            bool aArrivee = !string.IsNullOrWhiteSpace(arrivee);
            bool aDepart = !string.IsNullOrWhiteSpace(depart);
            DateTime? dateArrivee = null;
            DateTime? dateDepart = null;

            if (aArrivee || aDepart)
            {
                if (!aArrivee || !aDepart)
                {
                    modele.MessageErreur = "Veuillez renseigner à la fois la date d'arrivée et la date de départ.";
                    modele.Resultat = new PageResult<ChambreCatalogueItemViewModel> { Page = 1, Taille = TaillePage };
                    return View(modele);
                }

                dateArrivee = ParseDate(arrivee);
                dateDepart = ParseDate(depart);

                if (!dateArrivee.HasValue || !dateDepart.HasValue)
                {
                    modele.MessageErreur = "Format de date invalide.";
                    modele.Resultat = new PageResult<ChambreCatalogueItemViewModel> { Page = 1, Taille = TaillePage };
                    return View(modele);
                }
                if (dateArrivee.Value.Date < DateTime.Today)
                {
                    modele.MessageErreur = "La date d'arrivée doit être aujourd'hui ou une date ultérieure.";
                    modele.Resultat = new PageResult<ChambreCatalogueItemViewModel> { Page = 1, Taille = TaillePage };
                    return View(modele);
                }
                if (dateDepart.Value.Date <= dateArrivee.Value.Date)
                {
                    modele.MessageErreur = "La date de départ doit être postérieure à la date d'arrivée.";
                    modele.Resultat = new PageResult<ChambreCatalogueItemViewModel> { Page = 1, Taille = TaillePage };
                    return View(modele);
                }

                modele.Arrivee = dateArrivee.Value.ToString("yyyy-MM-dd");
                modele.Depart = dateDepart.Value.ToString("yyyy-MM-dd");
                modele.RechercheParDates = true;
                modele.NbNuits = (dateDepart.Value.Date - dateArrivee.Value.Date).Days;
            }

            // Chargement des chambres (jamais les chambres en Maintenance)
            var items = new List<ChambreCatalogueItemViewModel>();
            if (modele.RechercheParDates)
            {
                var libres = _chambres.GetChambresLibres(
                    dateArrivee.Value, dateDepart.Value, typeId, modele.NbPersonnes);

                var cachePrix = new Dictionary<int, decimal>();
                foreach (var c in libres)
                {
                    if (!cachePrix.TryGetValue(c.TypeChambreId, out decimal prixSejour))
                    {
                        prixSejour = _tarifService.CalculerPrixSejour(
                            c.TypeChambreId, dateArrivee.Value, dateDepart.Value);
                        cachePrix[c.TypeChambreId] = prixSejour;
                    }

                    // Filtre prix maximum (prix moyen par nuit sur le sejour)
                    if (prixMax.HasValue && modele.NbNuits > 0 && (prixSejour / modele.NbNuits) > prixMax.Value)
                        continue;

                    items.Add(new ChambreCatalogueItemViewModel
                    {
                        Chambre = c,
                        PrixSejour = prixSejour,
                        NbNuits = modele.NbNuits
                    });
                }
            }
            else
            {
                var catalogue = _chambres.ListerCatalogue(typeId, nbPersonnes, prixMax);
                foreach (var c in catalogue)
                {
                    items.Add(new ChambreCatalogueItemViewModel
                    {
                        Chambre = c,
                        PrixSejour = null,
                        NbNuits = 0
                    });
                }
            }

            // Tri
            items = modele.Tri switch
            {
                "prix_desc" => items
                    .OrderByDescending(i => i.PrixSejour ?? i.Chambre.PrixBase)
                    .ThenBy(i => i.Chambre.Numero, StringComparer.OrdinalIgnoreCase)
                    .ToList(),
                "capacite_desc" => items
                    .OrderByDescending(i => i.Chambre.Capacite)
                    .ThenBy(i => i.PrixSejour ?? i.Chambre.PrixBase)
                    .ToList(),
                "capacite_asc" => items
                    .OrderBy(i => i.Chambre.Capacite)
                    .ThenBy(i => i.PrixSejour ?? i.Chambre.PrixBase)
                    .ToList(),
                _ => items
                    .OrderBy(i => i.PrixSejour ?? i.Chambre.PrixBase)
                    .ThenBy(i => i.Chambre.Numero, StringComparer.OrdinalIgnoreCase)
                    .ToList()
            };

            // Pagination (6 par page)
            int total = items.Count;
            int nbPages = Math.Max(1, (int)Math.Ceiling((double)total / TaillePage));
            int pageValide = Math.Clamp(page, 1, nbPages);

            modele.Resultat = new PageResult<ChambreCatalogueItemViewModel>
            {
                Items = items.Skip((pageValide - 1) * TaillePage).Take(TaillePage).ToList(),
                Total = total,
                Page = pageValide,
                Taille = TaillePage
            };
        }
        catch (Exception ex)
        {
            Logger.Erreur("ChambresController.Index", ex);
            modele.MessageErreur = "Impossible de charger les chambres pour le moment : " + ex.Message;
            modele.Resultat = new PageResult<ChambreCatalogueItemViewModel> { Page = 1, Taille = TaillePage };
        }

        return View(modele);
    }

    [HttpGet]
    public IActionResult Details(int id, string arrivee, string depart, int? nbPersonnes)
    {
        try
        {
            var chambre = _chambres.GetById(id);
            if (chambre == null || chambre.Statut == Constantes.StatutChambre.Maintenance)
                return NotFound();

            // TypeChambre.GetById charge deja Images (image principale en premier)
            var type = _types.GetById(chambre.TypeChambreId);
            if (type == null) return NotFound();

            var modele = new ChambreDetailsViewModel
            {
                Chambre = chambre,
                TypeChambre = type,
                TarifsAVenir = _tarifs.GetAVenirByType(chambre.TypeChambreId, DateTime.Today),
                NbPersonnes = nbPersonnes.HasValue && nbPersonnes.Value >= 1 ? nbPersonnes.Value : 1
            };

            DateTime? a = ParseDate(arrivee);
            DateTime? d = ParseDate(depart);
            if (a.HasValue && d.HasValue && d.Value.Date > a.Value.Date)
            {
                modele.Arrivee = a.Value.ToString("yyyy-MM-dd");
                modele.Depart = d.Value.ToString("yyyy-MM-dd");
                modele.NbNuits = (d.Value.Date - a.Value.Date).Days;
                modele.PrixSejour = _tarifService.CalculerPrixSejour(
                    chambre.TypeChambreId, a.Value, d.Value);
            }

            return View(modele);
        }
        catch (Exception ex)
        {
            Logger.Erreur("ChambresController.Details", ex);
            TempData["Erreur"] = "Erreur lors du chargement de la chambre : " + ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    private static DateTime? ParseDate(string texte)
    {
        if (string.IsNullOrWhiteSpace(texte)) return null;
        return DateTime.TryParseExact(texte.Trim(), FormatsDate, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var d) ? d.Date : null;
    }
}
