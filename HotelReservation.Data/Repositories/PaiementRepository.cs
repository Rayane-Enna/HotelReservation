using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;

namespace HotelReservation.Data.Repositories;

// Proprietaire : TACHE 3
// Table Paiements.
public class PaiementRepository
{
    private const string Colonnes =
        "p.Id, p.ReservationId, p.Montant, p.Mode, p.Statut, p.DatePaiement, " +
        "r.CodeReservation, c.Prenom + ' ' + c.Nom AS ClientNomComplet";

    private const string Jointures =
        " FROM Paiements p " +
        "INNER JOIN Reservations r ON r.Id = p.ReservationId " +
        "INNER JOIN Clients c ON c.Id = r.ClientId";

    private static readonly Dictionary<string, string> TrisAutorises =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "DatePaiement", "p.DatePaiement" },
            { "Montant", "p.Montant" },
            { "Mode", "p.Mode" },
            { "Statut", "p.Statut" },
            { "Code", "r.CodeReservation" },
            { "Client", "c.Nom, c.Prenom" }
        };

    // Informations d'affichage supplementaires, sans modifier le modele Paiement.
    public class PaiementAffichage : Paiement
    {
        public string CodeReservation { get; set; }
        public string ClientNomComplet { get; set; }
    }

    private static PaiementAffichage Lire(SqlDataReader r)
    {
        return new PaiementAffichage
        {
            Id = Convert.ToInt32(r["Id"]),
            ReservationId = Convert.ToInt32(r["ReservationId"]),
            Montant = Convert.ToDecimal(r["Montant"]),
            Mode = SqlOutils.Texte(r["Mode"]),
            Statut = SqlOutils.Texte(r["Statut"]),
            DatePaiement = Convert.ToDateTime(r["DatePaiement"]),
            CodeReservation = SqlOutils.Texte(r["CodeReservation"]),
            ClientNomComplet = SqlOutils.Texte(r["ClientNomComplet"])
        };
    }

    private static string Tri(string colonneTri, bool croissant)
    {
        string colonne = TrisAutorises.TryGetValue(colonneTri ?? "", out var autorise)
            ? autorise : "p.DatePaiement";
        return " ORDER BY " + colonne + (croissant ? " ASC" : " DESC") + ", p.Id DESC";
    }

    public List<Paiement> GetByReservation(int reservationId)
    {
        var liste = new List<Paiement>();
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("SELECT " + Colonnes + Jointures +
                " WHERE p.ReservationId = @id ORDER BY p.DatePaiement DESC, p.Id DESC", cn);
            cmd.Parameters.AddWithValue("@id", reservationId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) liste.Add(Lire(r));
        }
        catch (Exception ex)
        {
            Logger.Erreur("PaiementRepository.GetByReservation", ex);
            throw;
        }
        return liste;
    }

    public decimal GetTotalPaye(int reservationId)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT ISNULL(SUM(Montant), 0) FROM Paiements WHERE ReservationId = @id AND Statut = 'Valide'", cn);
            cmd.Parameters.AddWithValue("@id", reservationId);
            return Convert.ToDecimal(cmd.ExecuteScalar());
        }
        catch (Exception ex)
        {
            Logger.Erreur("PaiementRepository.GetTotalPaye", ex);
            throw;
        }
    }

    // Ajout d'un paiement : controles du montant, du reste a payer et du statut, le tout dans une transaction.
    public int Ajouter(Paiement p)
    {
        if (p == null) throw new ArgumentNullException(nameof(p));
        if (p.Montant <= 0) throw new InvalidOperationException("Le montant du paiement doit etre superieur a 0.");
        if (p.Mode != Constantes.ModePaiement.Especes &&
            p.Mode != Constantes.ModePaiement.Carte &&
            p.Mode != Constantes.ModePaiement.Virement)
            throw new InvalidOperationException("Mode de paiement inconnu (Especes, Carte ou Virement attendu).");

        SqlTransaction tx = null;
        try
        {
            using var cn = Db.Ouvrir();
            tx = cn.BeginTransaction();

            string statut;
            decimal prixTotal;
            decimal dejaPaye;
            using (var ctrl = new SqlCommand(
                "SELECT Statut, PrixTotal FROM Reservations WITH (UPDLOCK, HOLDLOCK) WHERE Id = @id", cn, tx))
            {
                ctrl.Parameters.AddWithValue("@id", p.ReservationId);
                using var r = ctrl.ExecuteReader();
                if (!r.Read()) throw new InvalidOperationException("Reservation introuvable.");
                statut = SqlOutils.Texte(r["Statut"]);
                prixTotal = Convert.ToDecimal(r["PrixTotal"]);
            }
            if (statut == Constantes.StatutReservation.Annulee ||
                statut == Constantes.StatutReservation.Terminee)
                throw new InvalidOperationException("Impossible d'ajouter un paiement sur une reservation " + statut + ".");

            using (var ctrl = new SqlCommand(
                "SELECT ISNULL(SUM(Montant), 0) FROM Paiements WITH (UPDLOCK, HOLDLOCK) " +
                "WHERE ReservationId = @id AND Statut = 'Valide'", cn, tx))
            {
                ctrl.Parameters.AddWithValue("@id", p.ReservationId);
                dejaPaye = Convert.ToDecimal(ctrl.ExecuteScalar());
            }
            if (dejaPaye + p.Montant > prixTotal)
                throw new InvalidOperationException("Le paiement depasse le reste a payer (" +
                    (prixTotal - dejaPaye).ToString("0.00", CultureInfo.GetCultureInfo("fr-FR")) + " DH).");

            using var cmd = new SqlCommand(
                "INSERT INTO Paiements (ReservationId, Montant, Mode, Statut, DatePaiement) " +
                "VALUES (@reservationId, @montant, @mode, @statut, GETDATE()); SELECT SCOPE_IDENTITY();", cn, tx);
            cmd.Parameters.AddWithValue("@reservationId", p.ReservationId);
            cmd.Parameters.AddWithValue("@montant", p.Montant);
            cmd.Parameters.AddWithValue("@mode", p.Mode);
            cmd.Parameters.AddWithValue("@statut", Constantes.StatutPaiement.Valide);
            int id = Convert.ToInt32(cmd.ExecuteScalar());

            if (statut == Constantes.StatutReservation.EnAttente)
            {
                using var maj = new SqlCommand(
                    "UPDATE Reservations SET Statut = @confirmee WHERE Id = @id AND Statut = @enAttente", cn, tx);
                maj.Parameters.AddWithValue("@confirmee", Constantes.StatutReservation.Confirmee);
                maj.Parameters.AddWithValue("@enAttente", Constantes.StatutReservation.EnAttente);
                maj.Parameters.AddWithValue("@id", p.ReservationId);
                maj.ExecuteNonQuery();
            }

            tx.Commit();
            Logger.Info("Paiement ajoute : " + p.Montant.ToString("0.00", CultureInfo.GetCultureInfo("fr-FR")) +
                        " DH sur la reservation " + p.ReservationId);
            return id;
        }
        catch (Exception ex)
        {
            try { tx?.Rollback(); } catch { }
            if (!(ex is InvalidOperationException)) Logger.Erreur("PaiementRepository.Ajouter", ex);
            throw;
        }
    }

    // Remboursement : le paiement passe a Rembourse, il n'est jamais supprime.
    public bool Rembourser(int paiementId)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "UPDATE Paiements SET Statut = @rembourse WHERE Id = @id AND Statut = @valide", cn);
            cmd.Parameters.AddWithValue("@rembourse", Constantes.StatutPaiement.Rembourse);
            cmd.Parameters.AddWithValue("@valide", Constantes.StatutPaiement.Valide);
            cmd.Parameters.AddWithValue("@id", paiementId);
            int n = cmd.ExecuteNonQuery();
            if (n > 0) Logger.Info("Paiement rembourse : " + paiementId);
            return n > 0;
        }
        catch (Exception ex)
        {
            Logger.Erreur("PaiementRepository.Rembourser", ex);
            throw;
        }
    }

    public PageResult<Paiement> Lister(string recherche, string mode, string statut, DateTime? du, DateTime? au,
        string colonneTri, bool croissant, int page, int taille)
    {
        var affichage = ListerAffichage(recherche, mode, statut, du, au, colonneTri, croissant, page, taille);
        var resultat = new PageResult<Paiement>
        {
            Items = affichage.Items.Cast<Paiement>().ToList(),
            Total = affichage.Total,
            Page = affichage.Page,
            Taille = affichage.Taille
        };
        return resultat;
    }

    // Variante avec code de reservation et client pour les ecrans.
    public PageResult<PaiementAffichage> ListerAffichage(string recherche, string mode, string statut,
        DateTime? du, DateTime? au, string colonneTri, bool croissant, int page, int taille)
    {
        var resultat = new PageResult<PaiementAffichage>
        {
            Page = Math.Max(1, page),
            Taille = taille <= 0 ? 10 : taille
        };
        var conditions = new List<string>();
        var filtres = new List<KeyValuePair<string, object>>();

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            conditions.Add("(r.CodeReservation LIKE @r OR c.Nom LIKE @r OR c.Prenom LIKE @r)");
            filtres.Add(new KeyValuePair<string, object>("@r", SqlOutils.Like(recherche)));
        }
        if (!string.IsNullOrWhiteSpace(mode))
        {
            conditions.Add("p.Mode = @mode");
            filtres.Add(new KeyValuePair<string, object>("@mode", mode.Trim()));
        }
        if (!string.IsNullOrWhiteSpace(statut))
        {
            conditions.Add("p.Statut = @statut");
            filtres.Add(new KeyValuePair<string, object>("@statut", statut.Trim()));
        }
        if (du.HasValue)
        {
            conditions.Add("p.DatePaiement >= @du");
            filtres.Add(new KeyValuePair<string, object>("@du", du.Value.Date));
        }
        if (au.HasValue)
        {
            conditions.Add("p.DatePaiement < @auSuivant");
            filtres.Add(new KeyValuePair<string, object>("@auSuivant", au.Value.Date.AddDays(1)));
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
            Logger.Erreur("PaiementRepository.ListerAffichage", ex);
            throw;
        }
        return resultat;
    }

    public void ExporterCsv(string chemin)
    {
        var liste = ListerAffichage(null, null, null, null, null, "DatePaiement", false, 1, int.MaxValue).Items;
        var sb = new StringBuilder();
        sb.AppendLine("Date;Code;Client;Montant;Mode;Statut");
        CultureInfo fr = CultureInfo.GetCultureInfo("fr-FR");
        foreach (var p in liste)
        {
            sb.AppendLine(string.Join(";",
                p.DatePaiement.ToString("yyyy-MM-dd HH:mm:ss"),
                ReservationRepository.Champ(p.CodeReservation),
                ReservationRepository.Champ(p.ClientNomComplet),
                p.Montant.ToString("0.00", fr),
                Champ(p.Mode), Champ(p.Statut)));
        }
        File.WriteAllText(chemin, sb.ToString(), Encoding.UTF8);
        Logger.Info("Export CSV des paiements : " + Path.GetFileName(chemin) + " (" + liste.Count + " lignes)");
    }

    private static string Champ(string texte)
    {
        if (string.IsNullOrEmpty(texte)) return "";
        return texte.Replace(";", ",").Replace("\r", " ").Replace("\n", " ").Trim();
    }
}
