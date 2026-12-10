using System.Data.SqlClient;
using System.Text;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Services;

namespace HotelReservation.Data.Repositories;

// Proprietaire : TACHE 2
// Table Chambres : CRUD, disponibilite, recherche, filtres, pagination, import/export CSV.
public class ChambreRepository
{
    private const string EnTeteCsv = "Numero;Etage;TypeNom;Statut";

    private const string Colonnes =
        "c.Id, c.Numero, c.Etage, c.TypeChambreId, c.Statut, " +
        "tc.Nom AS TypeNom, tc.Capacite, tc.PrixBase, " +
        "(SELECT TOP 1 img.Chemin FROM ImagesChambre img " +
        " WHERE img.TypeChambreId = c.TypeChambreId " +
        " ORDER BY img.EstPrincipale DESC, img.Id ASC) AS ImagePrincipale";

    private const string Jointures =
        " FROM Chambres c INNER JOIN TypesChambre tc ON tc.Id = c.TypeChambreId";

    private static readonly Dictionary<string, string> TrisAutorises =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Numero", "c.Numero" },
            { "Etage", "c.Etage" },
            { "Type", "tc.Nom" },
            { "TypeNom", "tc.Nom" },
            { "Statut", "c.Statut" },
            { "Prix", "tc.PrixBase" },
            { "PrixBase", "tc.PrixBase" },
            { "Capacite", "tc.Capacite" }
        };

    private static readonly HashSet<string> StatutsValides = new HashSet<string>(StringComparer.Ordinal)
    {
        Constantes.StatutChambre.Disponible,
        Constantes.StatutChambre.Occupee,
        Constantes.StatutChambre.Maintenance
    };

    private static Chambre Lire(SqlDataReader r)
    {
        return new Chambre
        {
            Id = Convert.ToInt32(r["Id"]),
            Numero = SqlOutils.Texte(r["Numero"]),
            Etage = Convert.ToInt32(r["Etage"]),
            TypeChambreId = Convert.ToInt32(r["TypeChambreId"]),
            Statut = SqlOutils.Texte(r["Statut"]),
            TypeNom = SqlOutils.Texte(r["TypeNom"]),
            Capacite = Convert.ToInt32(r["Capacite"]),
            PrixBase = Convert.ToDecimal(r["PrixBase"]),
            ImagePrincipale = SqlOutils.Texte(r["ImagePrincipale"])
        };
    }

    private static string Tri(string colonneTri, bool croissant)
    {
        string colonne = TrisAutorises.TryGetValue(colonneTri ?? "", out var autorise) ? autorise : "c.Numero";
        return " ORDER BY " + colonne + (croissant ? " ASC" : " DESC") + ", c.Id ASC";
    }

    // CONTRAT 4.5 : retourne la chambre avec ses champs d'affichage ou null.
    public Chambre GetById(int id)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("SELECT " + Colonnes + Jointures + " WHERE c.Id = @id", cn);
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Lire(r) : null;
        }
        catch (Exception ex)
        {
            Logger.Erreur("ChambreRepository.GetById", ex);
            throw;
        }
    }

    public bool NumeroExiste(string numero, int? idAExclure = null)
    {
        if (string.IsNullOrWhiteSpace(numero)) return false;
        try
        {
            using var cn = Db.Ouvrir();
            string sql = "SELECT COUNT(*) FROM Chambres WHERE LOWER(Numero) = LOWER(@numero)";
            if (idAExclure.HasValue) sql += " AND Id <> @exclu";
            using var cmd = new SqlCommand(sql, cn);
            cmd.Parameters.AddWithValue("@numero", numero.Trim());
            if (idAExclure.HasValue) cmd.Parameters.AddWithValue("@exclu", idAExclure.Value);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
        catch (Exception ex)
        {
            Logger.Erreur("ChambreRepository.NumeroExiste", ex);
            throw;
        }
    }

    public int Ajouter(Chambre c)
    {
        Valider(c, null);
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "INSERT INTO Chambres (Numero, Etage, TypeChambreId, Statut) " +
                "VALUES (@numero, @etage, @typeId, @statut); SELECT SCOPE_IDENTITY();", cn);
            cmd.Parameters.AddWithValue("@numero", c.Numero.Trim());
            cmd.Parameters.AddWithValue("@etage", c.Etage);
            cmd.Parameters.AddWithValue("@typeId", c.TypeChambreId);
            cmd.Parameters.AddWithValue("@statut", c.Statut);

            int id = Convert.ToInt32(cmd.ExecuteScalar());
            c.Id = id;
            Logger.Info("Chambre créée : " + c.Numero.Trim() + " (id=" + id + ")");
            return id;
        }
        catch (Exception ex)
        {
            if (!(ex is InvalidOperationException)) Logger.Erreur("ChambreRepository.Ajouter", ex);
            throw;
        }
    }

    public bool Modifier(Chambre c)
    {
        if (c == null || c.Id <= 0) throw new InvalidOperationException("Chambre invalide.");
        Valider(c, c.Id);
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "UPDATE Chambres SET Numero = @numero, Etage = @etage, TypeChambreId = @typeId, Statut = @statut " +
                "WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@numero", c.Numero.Trim());
            cmd.Parameters.AddWithValue("@etage", c.Etage);
            cmd.Parameters.AddWithValue("@typeId", c.TypeChambreId);
            cmd.Parameters.AddWithValue("@statut", c.Statut);
            cmd.Parameters.AddWithValue("@id", c.Id);

            int n = cmd.ExecuteNonQuery();
            if (n > 0) Logger.Info("Chambre modifiée : " + c.Numero.Trim() + " (id=" + c.Id + ")");
            return n > 0;
        }
        catch (Exception ex)
        {
            if (!(ex is InvalidOperationException)) Logger.Erreur("ChambreRepository.Modifier", ex);
            throw;
        }
    }

    // Refuse si la chambre a des reservations.
    public bool Supprimer(int id)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using (var ctrl = new SqlCommand("SELECT COUNT(*) FROM Reservations WHERE ChambreId = @id", cn))
            {
                ctrl.Parameters.AddWithValue("@id", id);
                int nbRes = Convert.ToInt32(ctrl.ExecuteScalar());
                if (nbRes > 0)
                    throw new InvalidOperationException(
                        "Impossible de supprimer cette chambre : elle possède " + nbRes + " réservation(s).");
            }

            using var cmd = new SqlCommand("DELETE FROM Chambres WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@id", id);
            int n = cmd.ExecuteNonQuery();
            if (n > 0) Logger.Info("Chambre supprimée : id=" + id);
            return n > 0;
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new InvalidOperationException("Impossible de supprimer cette chambre car elle possède des réservations.");
        }
        catch (Exception ex)
        {
            if (!(ex is InvalidOperationException)) Logger.Erreur("ChambreRepository.Supprimer", ex);
            throw;
        }
    }

    public bool ChangerStatut(int chambreId, string statut)
    {
        if (string.IsNullOrWhiteSpace(statut) || !StatutsValides.Contains(statut.Trim()))
            throw new InvalidOperationException("Statut invalide. Valeurs attendues : Disponible, Occupee ou Maintenance.");

        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("UPDATE Chambres SET Statut = @statut WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@statut", statut.Trim());
            cmd.Parameters.AddWithValue("@id", chambreId);
            int n = cmd.ExecuteNonQuery();
            if (n > 0) Logger.Info("Statut de la chambre " + chambreId + " changé en " + statut.Trim());
            return n > 0;
        }
        catch (Exception ex)
        {
            Logger.Erreur("ChambreRepository.ChangerStatut", ex);
            throw;
        }
    }

    // CONTRAT 4.5 : chambres libres sur [arrivee, depart) dont Capacite >= nbPersonnes,
    // hors Maintenance, sans reservation EnAttente/Confirmee ni indisponibilite qui chevauche.
    // Triees par prix croissant.
    public List<Chambre> GetChambresLibres(DateTime arrivee, DateTime depart, int? typeChambreId, int nbPersonnes)
    {
        var liste = new List<Chambre>();
        DateTime a = arrivee.Date;
        DateTime d = depart.Date;
        if (d <= a) return liste;

        try
        {
            using var cn = Db.Ouvrir();
            var sb = new StringBuilder();
            sb.Append("SELECT ").Append(Colonnes).Append(Jointures);
            sb.Append(" WHERE c.Statut <> 'Maintenance' AND tc.Capacite >= @nb");
            if (typeChambreId.HasValue)
                sb.Append(" AND c.TypeChambreId = @typeId");

            sb.Append(" AND NOT EXISTS (SELECT 1 FROM Reservations r WHERE r.ChambreId = c.Id ")
              .Append("AND r.Statut IN ('EnAttente','Confirmee') AND @arrivee < r.DateDepart AND @depart > r.DateArrivee)");

            // Chevauchement d'indisponibilite : regle [A1, D1) vs [DateDebut, DateFin)
            // (si DateDebut = DateFin, bloque cette journee).
            sb.Append(" AND NOT EXISTS (SELECT 1 FROM Indisponibilites i WHERE i.ChambreId = c.Id ")
              .Append("AND @arrivee < CASE WHEN i.DateFin = i.DateDebut THEN DATEADD(DAY, 1, i.DateFin) ELSE i.DateFin END ")
              .Append("AND @depart > i.DateDebut)");

            sb.Append(" ORDER BY tc.PrixBase ASC, c.Numero ASC");

            using var cmd = new SqlCommand(sb.ToString(), cn);
            cmd.Parameters.AddWithValue("@nb", Math.Max(1, nbPersonnes));
            cmd.Parameters.AddWithValue("@arrivee", a);
            cmd.Parameters.AddWithValue("@depart", d);
            if (typeChambreId.HasValue)
                cmd.Parameters.AddWithValue("@typeId", typeChambreId.Value);

            using var r = cmd.ExecuteReader();
            while (r.Read()) liste.Add(Lire(r));
        }
        catch (Exception ex)
        {
            Logger.Erreur("ChambreRepository.GetChambresLibres", ex);
            throw;
        }

        // Tri par prix de sejour croissant (tient compte des tarifs saisonniers), puis numero.
        if (liste.Count > 1)
        {
            var tarifService = new TarifService();
            var prixParType = new Dictionary<int, decimal>();
            foreach (int tid in liste.Select(c => c.TypeChambreId).Distinct())
                prixParType[tid] = tarifService.CalculerPrixSejour(tid, a, d);

            liste = liste
                .OrderBy(c => prixParType[c.TypeChambreId])
                .ThenBy(c => c.PrixBase)
                .ThenBy(c => c.Numero, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        return liste;
    }

    // CONTRAT 4.5 : vrai si la chambre est libre sur la periode [arrivee, depart).
    public bool EstLibre(int chambreId, DateTime arrivee, DateTime depart)
    {
        DateTime a = arrivee.Date;
        DateTime d = depart.Date;
        if (d <= a) return false;

        try
        {
            using var cn = Db.Ouvrir();
            string sql =
                "SELECT COUNT(*) FROM Chambres c " +
                "WHERE c.Id = @id AND c.Statut <> 'Maintenance' " +
                "AND NOT EXISTS (SELECT 1 FROM Reservations r WHERE r.ChambreId = c.Id " +
                "  AND r.Statut IN ('EnAttente','Confirmee') AND @arrivee < r.DateDepart AND @depart > r.DateArrivee) " +
                "AND NOT EXISTS (SELECT 1 FROM Indisponibilites i WHERE i.ChambreId = c.Id " +
                "  AND @arrivee < CASE WHEN i.DateFin = i.DateDebut THEN DATEADD(DAY, 1, i.DateFin) ELSE i.DateFin END " +
                "  AND @depart > i.DateDebut)";

            using var cmd = new SqlCommand(sql, cn);
            cmd.Parameters.AddWithValue("@id", chambreId);
            cmd.Parameters.AddWithValue("@arrivee", a);
            cmd.Parameters.AddWithValue("@depart", d);

            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
        catch (Exception ex)
        {
            Logger.Erreur("ChambreRepository.EstLibre", ex);
            throw;
        }
    }

    // Liste paginee pour le back-office avec recherche, filtres Type / Statut / Etage et tri.
    public PageResult<Chambre> Lister(string recherche, int? typeId, string statut, int? etage,
        string colonneTri, bool croissant, int page, int taille)
    {
        var resultat = new PageResult<Chambre>
        {
            Page = Math.Max(1, page),
            Taille = taille <= 0 ? 10 : taille
        };

        var conditions = new List<string>();
        var filtres = new List<KeyValuePair<string, object>>();

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            conditions.Add("(c.Numero LIKE @r OR tc.Nom LIKE @r)");
            filtres.Add(new KeyValuePair<string, object>("@r", SqlOutils.Like(recherche)));
        }
        if (typeId.HasValue)
        {
            conditions.Add("c.TypeChambreId = @typeId");
            filtres.Add(new KeyValuePair<string, object>("@typeId", typeId.Value));
        }
        if (!string.IsNullOrWhiteSpace(statut))
        {
            conditions.Add("c.Statut = @statut");
            filtres.Add(new KeyValuePair<string, object>("@statut", statut.Trim()));
        }
        if (etage.HasValue)
        {
            conditions.Add("c.Etage = @etage");
            filtres.Add(new KeyValuePair<string, object>("@etage", etage.Value));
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
            Logger.Erreur("ChambreRepository.Lister", ex);
            throw;
        }
        return resultat;
    }

    // Catalogue public web : exclut toujours les chambres en Maintenance.
    public List<Chambre> ListerCatalogue(int? typeId, int? nbPersonnes, decimal? prixMax)
    {
        var liste = new List<Chambre>();
        var conditions = new List<string> { "c.Statut <> 'Maintenance'" };
        var filtres = new List<KeyValuePair<string, object>>();

        if (typeId.HasValue)
        {
            conditions.Add("c.TypeChambreId = @typeId");
            filtres.Add(new KeyValuePair<string, object>("@typeId", typeId.Value));
        }
        if (nbPersonnes.HasValue && nbPersonnes.Value > 0)
        {
            conditions.Add("tc.Capacite >= @nb");
            filtres.Add(new KeyValuePair<string, object>("@nb", nbPersonnes.Value));
        }
        if (prixMax.HasValue && prixMax.Value >= 0)
        {
            conditions.Add("tc.PrixBase <= @prixMax");
            filtres.Add(new KeyValuePair<string, object>("@prixMax", prixMax.Value));
        }

        string sql = "SELECT " + Colonnes + Jointures +
                     " WHERE " + string.Join(" AND ", conditions) +
                     " ORDER BY tc.PrixBase ASC, c.Numero ASC";

        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(sql, cn);
            foreach (var f in filtres) cmd.Parameters.AddWithValue(f.Key, f.Value);
            using var r = cmd.ExecuteReader();
            while (r.Read()) liste.Add(Lire(r));
        }
        catch (Exception ex)
        {
            Logger.Erreur("ChambreRepository.ListerCatalogue", ex);
            throw;
        }
        return liste;
    }

    public List<int> ListerEtages()
    {
        var etages = new List<int>();
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("SELECT DISTINCT Etage FROM Chambres ORDER BY Etage ASC", cn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) etages.Add(Convert.ToInt32(r["Etage"]));
        }
        catch (Exception ex)
        {
            Logger.Erreur("ChambreRepository.ListerEtages", ex);
            throw;
        }
        return etages;
    }

    // Export CSV UTF-8 (avec BOM pour Excel) : Numero;Etage;TypeNom;Statut
    public void ExporterCsv(string chemin)
    {
        var chambres = Lister(null, null, null, null, "Numero", true, 1, int.MaxValue).Items;
        var lignes = new List<string> { EnTeteCsv };
        foreach (var c in chambres)
        {
            lignes.Add(string.Join(";", new[]
            {
                NettoyerCsv(c.Numero),
                c.Etage.ToString(),
                NettoyerCsv(c.TypeNom),
                NettoyerCsv(c.Statut)
            }));
        }
        File.WriteAllLines(chemin, lignes, new UTF8Encoding(true));
        Logger.Info("Export CSV des chambres (" + Path.GetFileName(chemin) + ") : " + chambres.Count + " ligne(s)");
    }

    // Import CSV UTF-8 : Numero;Etage;TypeNom;Statut (lecture avec StreamReader).
    public ImportResultat ImporterCsv(string chemin)
    {
        var res = new ImportResultat();
        var typesParNom = new TypeChambreRepository().ListerTous()
            .ToDictionary(t => t.Nom.Trim(), t => t, StringComparer.OrdinalIgnoreCase);
        var numerosDuFichier = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        using (var reader = new StreamReader(chemin, Encoding.UTF8))
        {
            int numeroLigne = 0;
            string ligne;
            while ((ligne = reader.ReadLine()) != null)
            {
                numeroLigne++;
                if (numeroLigne == 1) continue; // ligne d'en-tetes
                if (string.IsNullOrWhiteSpace(ligne)) continue;

                string[] c = DecouperCsv(ligne, 4);
                string erreur = null;
                int etage = 0;
                TypeChambre type = null;

                if (c.Length != 4)
                    erreur = "4 colonnes attendues (" + EnTeteCsv + ")";
                else if (string.IsNullOrWhiteSpace(c[0]))
                    erreur = "le numéro de chambre est obligatoire";
                else if (c[0].Length > 10)
                    erreur = "le numéro dépasse 10 caractères (" + c[0] + ")";
                else if (!int.TryParse(c[1], out etage))
                    erreur = "étage invalide (" + c[1] + ")";
                else if (string.IsNullOrWhiteSpace(c[2]) || !typesParNom.TryGetValue(c[2], out type))
                    erreur = "type de chambre inconnu (" + c[2] + ")";
                else if (!StatutsValides.Contains(c[3]))
                    erreur = "statut invalide (" + c[3] + "), attendu Disponible, Occupee ou Maintenance";
                else if (numerosDuFichier.Contains(c[0]) || NumeroExiste(c[0], null))
                    erreur = "numéro de chambre déjà existant (" + c[0] + ")";

                if (erreur != null)
                {
                    res.Ignores++;
                    res.Erreurs.Add("Ligne " + numeroLigne + " : " + erreur);
                    continue;
                }

                try
                {
                    Ajouter(new Chambre
                    {
                        Numero = c[0],
                        Etage = etage,
                        TypeChambreId = type.Id,
                        Statut = c[3]
                    });
                    numerosDuFichier.Add(c[0]);
                    res.Importes++;
                }
                catch (Exception ex)
                {
                    res.Ignores++;
                    res.Erreurs.Add("Ligne " + numeroLigne + " : " + ex.Message);
                }
            }
        }

        Logger.Info("Import CSV des chambres (" + Path.GetFileName(chemin) + ") : " +
                    res.Importes + " importée(s), " + res.Ignores + " ignorée(s)");
        return res;
    }

    private void Valider(Chambre c, int? idAExclure)
    {
        if (c == null) throw new ArgumentNullException(nameof(c));
        if (string.IsNullOrWhiteSpace(c.Numero))
            throw new InvalidOperationException("Le numéro de chambre est obligatoire.");
        if (c.Numero.Trim().Length > 10)
            throw new InvalidOperationException("Le numéro de chambre ne doit pas dépasser 10 caractères.");
        if (c.TypeChambreId <= 0)
            throw new InvalidOperationException("Le type de chambre est obligatoire.");
        if (string.IsNullOrWhiteSpace(c.Statut))
            c.Statut = Constantes.StatutChambre.Disponible;
        c.Statut = c.Statut.Trim();
        if (!StatutsValides.Contains(c.Statut))
            throw new InvalidOperationException("Statut invalide (Disponible, Occupee ou Maintenance).");
        if (NumeroExiste(c.Numero, idAExclure))
            throw new InvalidOperationException("Une chambre portant le numéro " + c.Numero.Trim() + " existe déjà.");
    }

    private static string[] DecouperCsv(string ligne, int attendu)
    {
        var cols = ligne.Split(';').Select(x => x.Trim()).ToList();
        while (cols.Count > attendu && cols[cols.Count - 1] == "") cols.RemoveAt(cols.Count - 1);
        return cols.ToArray();
    }

    private static string NettoyerCsv(string valeur)
    {
        return (valeur ?? "").Replace(";", ",").Replace("\r", " ").Replace("\n", " ").Trim();
    }
}
