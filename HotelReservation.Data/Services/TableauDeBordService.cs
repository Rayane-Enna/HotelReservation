using System.Data.SqlClient;
using System.Globalization;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;

namespace HotelReservation.Data.Services;

// Proprietaire : TACHE 2
// Tableau de bord et alertes. Utilise les methodes du contrat 4.5 fournies par ReservationRepository (T3).
public class TableauDeBordService
{
    private readonly ReservationRepository _reservations = new ReservationRepository();

    public TableauDeBord Obtenir(DateTime jour)
    {
        DateTime date = jour.Date;
        var tb = new TableauDeBord { Jour = date };

        try
        {
            // 1. Compteurs des chambres (total et en maintenance)
            using (var cn = Db.Ouvrir())
            {
                using var cmd = new SqlCommand(
                    "SELECT COUNT(*) AS Total, " +
                    "SUM(CASE WHEN Statut = 'Maintenance' THEN 1 ELSE 0 END) AS EnMaintenance " +
                    "FROM Chambres", cn);
                using var r = cmd.ExecuteReader();
                if (r.Read())
                {
                    tb.TotalChambres = Convert.ToInt32(r["Total"]);
                    tb.ChambresEnMaintenance = r["EnMaintenance"] == DBNull.Value
                        ? 0 : Convert.ToInt32(r["EnMaintenance"]);
                }
            }

            tb.ChambresHorsMaintenance = Math.Max(0, tb.TotalChambres - tb.ChambresEnMaintenance);

            // 2. Occupation, arrivees et departs du jour (methodes T3 du contrat 4.5)
            tb.ChambresOccupees = _reservations.CompterChambresOccupees(date);
            tb.ChambresLibres = Math.Max(0, tb.ChambresHorsMaintenance - tb.ChambresOccupees);
            tb.TauxOccupation = tb.ChambresHorsMaintenance == 0
                ? 0.0
                : Math.Round((double)tb.ChambresOccupees * 100.0 / tb.ChambresHorsMaintenance, 1);

            tb.ArriveesDuJour = _reservations.GetArriveesDu(date);
            tb.DepartsDuJour = _reservations.GetDepartsDu(date);

            // 3. Prochaines arrivees dans les 7 prochains jours (EnAttente ou Confirmee)
            var listeProchaines = _reservations.Lister(
                null, null, date, date.AddDays(7), null, "DateArrivee", true, 1, 200).Items;
            tb.ProchainesArrivees = listeProchaines
                .Where(r => r.Statut == Constantes.StatutReservation.EnAttente ||
                            r.Statut == Constantes.StatutReservation.Confirmee)
                .ToList();

            // 4. Chiffre d'affaires du mois en cours et des 6 derniers mois (methode T3)
            var cultureFr = CultureInfo.GetCultureInfo("fr-FR");
            for (int offset = -5; offset <= 0; offset++)
            {
                DateTime moisDate = new DateTime(date.Year, date.Month, 1).AddMonths(offset);
                DateTime debutMois = moisDate;
                DateTime finMois = moisDate.AddMonths(1).AddDays(-1);
                decimal ca = _reservations.GetChiffreAffaires(debutMois, finMois);

                tb.ChiffreAffaires6Mois.Add(new ChiffreAffairesMois
                {
                    Annee = moisDate.Year,
                    Mois = moisDate.Month,
                    Libelle = moisDate.ToString("MMM yyyy", cultureFr),
                    Montant = ca
                });

                if (offset == 0) tb.ChiffreAffairesMoisEnCours = ca;
            }

            // 5. Alertes :
            // (a) Reservations en attente depuis plus de 2 jours (methode T3)
            tb.ReservationsEnAttentePlus2Jours = _reservations.GetEnAttenteDepuis(2);
            foreach (var r in tb.ReservationsEnAttentePlus2Jours)
            {
                int joursAttente = Math.Max(2, (int)(DateTime.Now - r.DateCreation).TotalDays);
                tb.Alertes.Add(new AlerteTableauDeBord
                {
                    Categorie = "Réservation en attente",
                    Reference = r.CodeReservation,
                    Severite = "Warning",
                    Message = r.CodeReservation + " — Chambre " + r.ChambreNumero + " (" + r.ClientNomComplet +
                              ") en attente depuis " + joursAttente + " jour(s).",
                    Detail = "Réservation : " + r.CodeReservation +
                             "\nClient : " + r.ClientNomComplet + " (" + r.ClientEmail + ")" +
                             "\nChambre : " + r.ChambreNumero + " (" + r.TypeNom + ")" +
                             "\nSéjour : du " + r.DateArrivee.ToString("dd/MM/yyyy") + " au " + r.DateDepart.ToString("dd/MM/yyyy") +
                             "\nCréée le : " + r.DateCreation.ToString("dd/MM/yyyy HH:mm") +
                             "\nAction conseillée : confirmer ou contacter le client depuis l'écran Réservations."
                });
            }

            // (b) Chambres en maintenance / indisponibilite depuis plus de 7 jours et encore en cours
            tb.ChambresMaintenancePlus7Jours = ChargerMaintenancesLongues(date);
            foreach (var m in tb.ChambresMaintenancePlus7Jours)
            {
                tb.Alertes.Add(new AlerteTableauDeBord
                {
                    Categorie = "Maintenance prolongée",
                    Reference = "Chambre " + m.ChambreNumero,
                    Severite = "Danger",
                    Message = "Chambre " + m.ChambreNumero + " indisponible depuis " + m.JoursEcoules +
                              " jour(s) (depuis le " + m.DateDebut.ToString("dd/MM/yyyy") + ").",
                    Detail = "Chambre : " + m.ChambreNumero +
                             "\nDébut indisponibilité : " + m.DateDebut.ToString("dd/MM/yyyy") +
                             "\nFin prévue : " + m.DateFin.ToString("dd/MM/yyyy") +
                             "\nMotif : " + (string.IsNullOrWhiteSpace(m.Motif) ? "Non précisé" : m.Motif) +
                             "\nAction conseillée : vérifier l'avancement dans l'écran Chambres."
                });
            }

            // (c) Rappel des arrivees du jour
            if (tb.ArriveesDuJour.Count > 0)
            {
                string codes = string.Join(", ", tb.ArriveesDuJour.Select(a => a.CodeReservation + " (ch. " + a.ChambreNumero + ")"));
                tb.Alertes.Add(new AlerteTableauDeBord
                {
                    Categorie = "Arrivées du jour",
                    Reference = tb.ArriveesDuJour.Count + " arrivée(s)",
                    Severite = "Info",
                    Message = tb.ArriveesDuJour.Count + " arrivée(s) attendue(s) le " + date.ToString("dd/MM/yyyy") + " : " + codes,
                    Detail = "Arrivées attendues le " + date.ToString("dd/MM/yyyy") + " :\n" +
                             string.Join("\n", tb.ArriveesDuJour.Select(a =>
                                 "• " + a.CodeReservation + " — " + a.ClientNomComplet + " (Chambre " + a.ChambreNumero + ", " + a.Statut + ")"))
                });
            }
            else
            {
                tb.Alertes.Add(new AlerteTableauDeBord
                {
                    Categorie = "Arrivées du jour",
                    Reference = "0 arrivée",
                    Severite = "Info",
                    Message = "Aucune arrivée attendue le " + date.ToString("dd/MM/yyyy") + ".",
                    Detail = "Aucune réservation EnAttente ou Confirmee n'a une date d'arrivée le " + date.ToString("dd/MM/yyyy") + "."
                });
            }

            return tb;
        }
        catch (Exception ex)
        {
            Logger.Erreur("TableauDeBordService.Obtenir", ex);
            throw;
        }
    }

    // Indisponibilites commencees il y a plus de 7 jours et encore en cours a la date "jour".
    private static List<AlerteMaintenance> ChargerMaintenancesLongues(DateTime jour)
    {
        var liste = new List<AlerteMaintenance>();
        using var cn = Db.Ouvrir();
        using var cmd = new SqlCommand(
            "SELECT i.ChambreId, c.Numero, i.DateDebut, i.DateFin, i.Motif " +
            "FROM Indisponibilites i " +
            "INNER JOIN Chambres c ON c.Id = i.ChambreId " +
            "WHERE i.DateDebut <= @limite AND i.DateFin >= @jour " +
            "ORDER BY i.DateDebut ASC", cn);
        cmd.Parameters.AddWithValue("@limite", jour.Date.AddDays(-7));
        cmd.Parameters.AddWithValue("@jour", jour.Date);

        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            DateTime debut = Convert.ToDateTime(r["DateDebut"]).Date;
            DateTime fin = Convert.ToDateTime(r["DateFin"]).Date;
            liste.Add(new AlerteMaintenance
            {
                ChambreId = Convert.ToInt32(r["ChambreId"]),
                ChambreNumero = SqlOutils.Texte(r["Numero"]),
                DateDebut = debut,
                DateFin = fin,
                Motif = SqlOutils.Texte(r["Motif"]),
                JoursEcoules = Math.Max(7, (jour.Date - debut).Days)
            });
        }
        return liste;
    }
}
