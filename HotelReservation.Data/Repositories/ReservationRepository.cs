using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Services;

namespace HotelReservation.Data.Repositories;

// Proprietaire : TACHE 3
// Table Reservations. Toutes les requetes sont parametrees (aucune concatenation de saisie utilisateur).
public class ReservationRepository
{
    private const string Colonnes =
        "r.Id, r.CodeReservation, r.ClientId, r.ChambreId, r.DateArrivee, r.DateDepart, " +
        "r.NbPersonnes, r.Statut, r.PrixTotal, r.DateCreation, r.CreeParUtilisateurId, " +
        "c.Prenom + ' ' + c.Nom AS ClientNomComplet, c.Email AS ClientEmail, " +
        "ch.Numero AS ChambreNumero, tc.Nom AS TypeNom, ISNULL(p.TotalPaye, 0) AS TotalPaye";

    private const string Jointures =
        " FROM Reservations r " +
        "INNER JOIN Clients c ON c.Id = r.ClientId " +
        "INNER JOIN Chambres ch ON ch.Id = r.ChambreId " +
        "INNER JOIN TypesChambre tc ON tc.Id = ch.TypeChambreId " +
        "LEFT JOIN (SELECT ReservationId, SUM(Montant) AS TotalPaye FROM Paiements " +
        "           WHERE Statut = 'Valide' GROUP BY ReservationId) p ON p.ReservationId = r.Id";

    private static readonly Dictionary<string, string> TrisAutorises =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "CodeReservation", "r.CodeReservation" },
            { "Client", "c.Nom, c.Prenom" },
            { "Chambre", "ch.Numero" },
            { "DateArrivee", "r.DateArrivee" },
            { "DateDepart", "r.DateDepart" },
            { "Statut", "r.Statut" },
            { "PrixTotal", "r.PrixTotal" },
            { "DateCreation", "r.DateCreation" }
        };

    private static Reservation Lire(SqlDataReader r)
    {
        return new Reservation
        {
            Id = Convert.ToInt32(r["Id"]),
            CodeReservation = SqlOutils.Texte(r["CodeReservation"]),
            ClientId = Convert.ToInt32(r["ClientId"]),
            ChambreId = Convert.ToInt32(r["ChambreId"]),
            DateArrivee = Convert.ToDateTime(r["DateArrivee"]),
            DateDepart = Convert.ToDateTime(r["DateDepart"]),
            NbPersonnes = Convert.ToInt32(r["NbPersonnes"]),
            Statut = SqlOutils.Texte(r["Statut"]),
            PrixTotal = Convert.ToDecimal(r["PrixTotal"]),
            DateCreation = Convert.ToDateTime(r["DateCreation"]),
            CreeParUtilisateurId = r["CreeParUtilisateurId"] == DBNull.Value
                ? (int?)null : Convert.ToInt32(r["CreeParUtilisateurId"]),
            ClientNomComplet = SqlOutils.Texte(r["ClientNomComplet"]),
            ClientEmail = SqlOutils.Texte(r["ClientEmail"]),
            ChambreNumero = SqlOutils.Texte(r["ChambreNumero"]),
            TypeNom = SqlOutils.Texte(r["TypeNom"]),
            TotalPaye = Convert.ToDecimal(r["TotalPaye"])
        };
    }

    private static string Tri(string colonneTri, bool croissant)
    {
        string colonne = TrisAutorises.TryGetValue(colonneTri ?? "", out var autorise)
            ? autorise : "r.DateCreation";
        return " ORDER BY " + colonne + (croissant ? " ASC" : " DESC") + ", r.Id DESC";
    }

    // La reservation avec ses champs d'affichage et le total paye.
    public Reservation GetById(int id)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("SELECT " + Colonnes + Jointures + " WHERE r.Id = @id", cn);
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Lire(r) : null;
        }
        catch (Exception ex)
        {
            Logger.Erreur("ReservationRepository.GetById", ex);
            throw;
        }
    }

    public Reservation GetByCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("SELECT " + Colonnes + Jointures +
                                           " WHERE r.CodeReservation = @code", cn);
            cmd.Parameters.AddWithValue("@code", code.Trim());
            using var r = cmd.ExecuteReader();
            return r.Read() ? Lire(r) : null;
        }
        catch (Exception ex)
        {
            Logger.Erreur("ReservationRepository.GetByCode", ex);
            throw;
        }
    }

    // CONTRAT 4.5 : historique d'un client, plus recent d'abord.
    public List<Reservation> GetByClient(int clientId)
    {
        var liste = new List<Reservation>();
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("SELECT " + Colonnes + Jointures +
                                           " WHERE r.ClientId = @clientId ORDER BY r.DateCreation DESC, r.Id DESC", cn);
            cmd.Parameters.AddWithValue("@clientId", clientId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) liste.Add(Lire(r));
        }
        catch (Exception ex)
        {
            Logger.Erreur("ReservationRepository.GetByClient", ex);
            throw;
        }
        return liste;
    }

    // CONTRAT 4.5 : arrivees du jour (EnAttente ou Confirmee).
    public List<Reservation> GetArriveesDu(DateTime jour)
    {
        var liste = new List<Reservation>();
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("SELECT " + Colonnes + Jointures +
                " WHERE r.DateArrivee = @jour AND r.Statut IN ('EnAttente','Confirmee')" +
                " ORDER BY r.CodeReservation", cn);
            cmd.Parameters.AddWithValue("@jour", jour.Date);
            using var r = cmd.ExecuteReader();
            while (r.Read()) liste.Add(Lire(r));
        }
        catch (Exception ex)
        {
            Logger.Erreur("ReservationRepository.GetArriveesDu", ex);
            throw;
        }
        return liste;
    }

    // CONTRAT 4.5 : departs du jour (Confirmee uniquement).
    public List<Reservation> GetDepartsDu(DateTime jour)
    {
        var liste = new List<Reservation>();
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("SELECT " + Colonnes + Jointures +
                " WHERE r.DateDepart = @jour AND r.Statut = 'Confirmee'" +
                " ORDER BY r.CodeReservation", cn);
            cmd.Parameters.AddWithValue("@jour", jour.Date);
            using var r = cmd.ExecuteReader();
            while (r.Read()) liste.Add(Lire(r));
        }
        catch (Exception ex)
        {
            Logger.Erreur("ReservationRepository.GetDepartsDu", ex);
            throw;
        }
        return liste;
    }

    // CONTRAT 4.5 : demandes en attente creees il y a plus de "jours" jours.
    public List<Reservation> GetEnAttenteDepuis(int jours)
    {
        var liste = new List<Reservation>();
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("SELECT " + Colonnes + Jointures +
                " WHERE r.Statut = 'EnAttente' AND r.DateCreation < @limite" +
                " ORDER BY r.DateCreation", cn);
            cmd.Parameters.AddWithValue("@limite", DateTime.Now.AddDays(-jours));
            using var r = cmd.ExecuteReader();
            while (r.Read()) liste.Add(Lire(r));
        }
        catch (Exception ex)
        {
            Logger.Erreur("ReservationRepository.GetEnAttenteDepuis", ex);
            throw;
        }
        return liste;
    }

    // CONTRAT 4.5 : chambres occupees par une reservation EnAttente/Confirmee couvrant la nuit du jour.
    public int CompterChambresOccupees(DateTime jour)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT COUNT(DISTINCT ChambreId) FROM Reservations " +
                "WHERE Statut IN ('EnAttente','Confirmee') AND DateArrivee <= @jour AND DateDepart > @jour", cn);
            cmd.Parameters.AddWithValue("@jour", jour.Date);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }
        catch (Exception ex)
        {
            Logger.Erreur("ReservationRepository.CompterChambresOccupees", ex);
            throw;
        }
    }

    // CONTRAT 4.5 : chiffre d'affaires = paiements Valide entre debut et fin inclus.
    public decimal GetChiffreAffaires(DateTime debut, DateTime fin)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT ISNULL(SUM(Montant), 0) FROM Paiements " +
                "WHERE Statut = 'Valide' AND CAST(DatePaiement AS DATE) BETWEEN @debut AND @fin", cn);
            cmd.Parameters.AddWithValue("@debut", debut.Date);
            cmd.Parameters.AddWithValue("@fin", fin.Date);
            return Convert.ToDecimal(cmd.ExecuteScalar());
        }
        catch (Exception ex)
        {
            Logger.Erreur("ReservationRepository.GetChiffreAffaires", ex);
            throw;
        }
    }

    // Creation : controles + transaction SQL avec verrouillage anti-double-reservation.
    public int Creer(Reservation r)
    {
        if (r == null) throw new ArgumentNullException(nameof(r));
        if (r.DateDepart <= r.DateArrivee)
            throw new InvalidOperationException("La date de depart doit etre posterieure a la date d'arrivee.");
        if (r.NbPersonnes < 1)
            throw new InvalidOperationException("Le nombre de personnes doit etre au moins 1.");

        SqlTransaction tx = null;
        try
        {
            using var cn = Db.Ouvrir();
            tx = cn.BeginTransaction();

            using (var ctrl = new SqlCommand("SELECT COUNT(*) FROM Clients WHERE Id = @id", cn, tx))
            {
                ctrl.Parameters.AddWithValue("@id", r.ClientId);
                if (Convert.ToInt32(ctrl.ExecuteScalar()) == 0)
                    throw new InvalidOperationException("Client introuvable.");
            }

            int typeChambreId;
            int capacite;
            string statutChambre;
            using (var ctrl = new SqlCommand(
                "SELECT c.TypeChambreId, t.Capacite, c.Statut FROM Chambres c WITH (UPDLOCK, HOLDLOCK) " +
                "INNER JOIN TypesChambre t ON t.Id = c.TypeChambreId WHERE c.Id = @id", cn, tx))
            {
                ctrl.Parameters.AddWithValue("@id", r.ChambreId);
                using var lecteur = ctrl.ExecuteReader();
                if (!lecteur.Read()) throw new InvalidOperationException("Chambre introuvable.");
                typeChambreId = Convert.ToInt32(lecteur["TypeChambreId"]);
                capacite = Convert.ToInt32(lecteur["Capacite"]);
                statutChambre = SqlOutils.Texte(lecteur["Statut"]);
            }

            if (r.NbPersonnes > capacite)
                throw new InvalidOperationException("Le nombre de personnes depasse la capacite de la chambre.");
            if (statutChambre == Constantes.StatutChambre.Maintenance)
                throw new InvalidOperationException("Cette chambre n'est plus disponible pour ces dates");

            using (var ctrl = new SqlCommand(
                "SELECT COUNT(*) FROM Reservations WITH (UPDLOCK, HOLDLOCK) " +
                "WHERE ChambreId = @chambreId AND Statut IN ('EnAttente','Confirmee') " +
                "AND @arrivee < DateDepart AND @depart > DateArrivee", cn, tx))
            {
                ctrl.Parameters.AddWithValue("@chambreId", r.ChambreId);
                ctrl.Parameters.AddWithValue("@arrivee", r.DateArrivee.Date);
                ctrl.Parameters.AddWithValue("@depart", r.DateDepart.Date);
                if (Convert.ToInt32(ctrl.ExecuteScalar()) > 0)
                    throw new InvalidOperationException("Cette chambre n'est plus disponible pour ces dates");
            }

            using (var ctrl = new SqlCommand(
                "SELECT COUNT(*) FROM Indisponibilites WHERE ChambreId = @chambreId " +
                "AND @arrivee < DateFin AND @depart > DateDebut", cn, tx))
            {
                ctrl.Parameters.AddWithValue("@chambreId", r.ChambreId);
                ctrl.Parameters.AddWithValue("@arrivee", r.DateArrivee.Date);
                ctrl.Parameters.AddWithValue("@depart", r.DateDepart.Date);
                if (Convert.ToInt32(ctrl.ExecuteScalar()) > 0)
                    throw new InvalidOperationException("Cette chambre n'est plus disponible pour ces dates");
            }

            decimal prix = new TarifService().CalculerPrixSejour(typeChambreId, r.DateArrivee, r.DateDepart);
            string code = "RES-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();

            using var cmd = new SqlCommand(
                "INSERT INTO Reservations (CodeReservation, ClientId, ChambreId, DateArrivee, DateDepart, " +
                "NbPersonnes, Statut, PrixTotal, DateCreation, CreeParUtilisateurId) " +
                "VALUES (@code, @clientId, @chambreId, @arrivee, @depart, @nb, @statut, @prix, GETDATE(), @creePar); " +
                "SELECT SCOPE_IDENTITY();", cn, tx);
            cmd.Parameters.AddWithValue("@code", code);
            cmd.Parameters.AddWithValue("@clientId", r.ClientId);
            cmd.Parameters.AddWithValue("@chambreId", r.ChambreId);
            cmd.Parameters.AddWithValue("@arrivee", r.DateArrivee.Date);
            cmd.Parameters.AddWithValue("@depart", r.DateDepart.Date);
            cmd.Parameters.AddWithValue("@nb", r.NbPersonnes);
            cmd.Parameters.AddWithValue("@statut", Constantes.StatutReservation.EnAttente);
            cmd.Parameters.AddWithValue("@prix", prix);
            cmd.Parameters.AddWithValue("@creePar", (object)r.CreeParUtilisateurId ?? DBNull.Value);

            int id = Convert.ToInt32(cmd.ExecuteScalar());
            tx.Commit();
            Logger.Info("Reservation creee : " + code + " (chambre " + r.ChambreId + ", " +
                        r.DateArrivee.ToString("yyyy-MM-dd") + " au " + r.DateDepart.ToString("yyyy-MM-dd") + ")");
            return id;
        }
        catch (Exception ex)
        {
            try { tx?.Rollback(); } catch { /* le rollback ne doit pas masquer l'erreur */ }
            if (!(ex is InvalidOperationException)) Logger.Erreur("ReservationRepository.Creer", ex);
            throw;
        }
    }

    public bool ChangerStatut(int id, string statut)
    {
        if (string.IsNullOrWhiteSpace(statut)) throw new ArgumentException("Statut obligatoire.", nameof(statut));
        var reservation = GetById(id);
        if (reservation == null) throw new InvalidOperationException("Reservation introuvable.");

        string actuel = reservation.Statut;
        bool ok =
            (actuel == Constantes.StatutReservation.EnAttente && statut == Constantes.StatutReservation.Confirmee) ||
            (actuel == Constantes.StatutReservation.EnAttente && statut == Constantes.StatutReservation.Annulee) ||
            (actuel == Constantes.StatutReservation.Confirmee && statut == Constantes.StatutReservation.Terminee) ||
            (actuel == Constantes.StatutReservation.Confirmee && statut == Constantes.StatutReservation.Annulee);

        if (!ok)
            throw new InvalidOperationException("Transition de statut refusee : " + actuel + " -> " + statut + ".");

        if (statut == Constantes.StatutReservation.Annulee)
        {
            Annuler(id);
            return true;
        }

        if (statut == Constantes.StatutReservation.Terminee && reservation.DateDepart.Date > DateTime.Today)
            throw new InvalidOperationException("Une reservation ne peut etre terminee qu'a partir de sa date de depart.");

        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "UPDATE Reservations SET Statut = @statut WHERE Id = @id AND Statut = @actuel", cn);
            cmd.Parameters.AddWithValue("@statut", statut);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@actuel", actuel);
            int n = cmd.ExecuteNonQuery();
            if (n > 0) Logger.Info("Reservation " + reservation.CodeReservation + " : " + actuel + " -> " + statut);
            return n > 0;
        }
        catch (Exception ex)
        {
            Logger.Erreur("ReservationRepository.ChangerStatut", ex);
            throw;
        }
    }

    // Annulation : tous les paiements Valide passent a Rembourse.
    public bool Annuler(int id)
    {
        var reservation = GetById(id);
        if (reservation == null) throw new InvalidOperationException("Reservation introuvable.");
        if (reservation.Statut == Constantes.StatutReservation.Annulee ||
            reservation.Statut == Constantes.StatutReservation.Terminee)
            throw new InvalidOperationException("Cette reservation ne peut plus etre modifiee.");

        SqlTransaction tx = null;
        try
        {
            using var cn = Db.Ouvrir();
            tx = cn.BeginTransaction();
            using (var cmd = new SqlCommand(
                "UPDATE Reservations SET Statut = @statut WHERE Id = @id AND Statut IN ('EnAttente','Confirmee')",
                cn, tx))
            {
                cmd.Parameters.AddWithValue("@statut", Constantes.StatutReservation.Annulee);
                cmd.Parameters.AddWithValue("@id", id);
                if (cmd.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException("Cette reservation ne peut plus etre annulee.");
            }
            using (var cmd = new SqlCommand(
                "UPDATE Paiements SET Statut = @rembourse WHERE ReservationId = @id AND Statut = @valide", cn, tx))
            {
                cmd.Parameters.AddWithValue("@rembourse", Constantes.StatutPaiement.Rembourse);
                cmd.Parameters.AddWithValue("@valide", Constantes.StatutPaiement.Valide);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            tx.Commit();
            Logger.Info("Reservation annulee : " + reservation.CodeReservation + " (paiements rembourses)");
            return true;
        }
        catch (Exception ex)
        {
            try { tx?.Rollback(); } catch { }
            if (!(ex is InvalidOperationException)) Logger.Erreur("ReservationRepository.Annuler", ex);
            throw;
        }
    }

    // Liste paginee avec recherche, filtres et tri sur liste blanche.
    public PageResult<Reservation> Lister(string recherche, string statut, DateTime? du, DateTime? au,
        int? clientId, string colonneTri, bool croissant, int page, int taille)
    {
        var resultat = new PageResult<Reservation>
        {
            Page = Math.Max(1, page),
            Taille = taille <= 0 ? 10 : taille
        };
        var conditions = new List<string>();
        var filtres = new List<KeyValuePair<string, object>>();

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            conditions.Add("(r.CodeReservation LIKE @r OR c.Nom LIKE @r OR c.Prenom LIKE @r OR ch.Numero LIKE @r)");
            filtres.Add(new KeyValuePair<string, object>("@r", SqlOutils.Like(recherche)));
        }
        if (!string.IsNullOrWhiteSpace(statut))
        {
            conditions.Add("r.Statut = @statut");
            filtres.Add(new KeyValuePair<string, object>("@statut", statut.Trim()));
        }
        if (du.HasValue)
        {
            conditions.Add("r.DateArrivee >= @du");
            filtres.Add(new KeyValuePair<string, object>("@du", du.Value.Date));
        }
        if (au.HasValue)
        {
            conditions.Add("r.DateArrivee <= @au");
            filtres.Add(new KeyValuePair<string, object>("@au", au.Value.Date));
        }
        if (clientId.HasValue)
        {
            conditions.Add("r.ClientId = @clientId");
            filtres.Add(new KeyValuePair<string, object>("@clientId", clientId.Value));
        }

        string where = conditions.Count == 0 ? "" : " WHERE " + string.Join(" AND ", conditions);
        string sql = "SELECT " + Colonnes + ", COUNT(*) OVER() AS Total" + Jointures + where +
                     Tri(colonneTri, croissant) + " OFFSET @offset ROWS FETCH NEXT @taille ROWS ONLY";

        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(sql, cn);
            foreach (var f in filtres) cmd.Parameters.AddWithValue(f.Key, f.Value);
            cmd.Parameters.AddWithValue("@offset", (resultat.Page - 1) * resultat.Taille);
            cmd.Parameters.AddWithValue("@taille", resultat.Taille);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                resultat.Items.Add(Lire(r));
                if (resultat.Total == 0) resultat.Total = Convert.ToInt32(r["Total"]);
            }
        }
        catch (Exception ex)
        {
            Logger.Erreur("ReservationRepository.Lister", ex);
            throw;
        }
        return resultat;
    }

    public void ExporterCsv(string chemin)
    {
        var liste = Lister(null, null, null, null, null, "DateCreation", false, 1, int.MaxValue).Items;
        var sb = new StringBuilder();
        sb.AppendLine("Code;Client;Chambre;Arrivee;Depart;Personnes;Statut;PrixTotal;TotalPaye");
        CultureInfo fr = CultureInfo.GetCultureInfo("fr-FR");
        foreach (var r in liste)
        {
            sb.AppendLine(string.Join(";",
                Champ(r.CodeReservation), Champ(r.ClientNomComplet), Champ(r.ChambreNumero),
                r.DateArrivee.ToString("yyyy-MM-dd"), r.DateDepart.ToString("yyyy-MM-dd"),
                r.NbPersonnes.ToString(CultureInfo.InvariantCulture), Champ(r.Statut),
                r.PrixTotal.ToString("0.00", fr), r.TotalPaye.ToString("0.00", fr)));
        }
        File.WriteAllText(chemin, sb.ToString(), Encoding.UTF8);
        Logger.Info("Export CSV des reservations : " + Path.GetFileName(chemin) + " (" + liste.Count + " lignes)");
    }

    internal static string Champ(string texte)
    {
        if (string.IsNullOrEmpty(texte)) return "";
        return texte.Replace(";", ",").Replace("\r", " ").Replace("\n", " ").Trim();
    }
}
