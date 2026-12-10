using HotelReservation.Data.Models;

namespace HotelReservation.Data.Services;

// Proprietaire : TACHE 2
// Donnees aggregees retournees par TableauDeBordService.Obtenir(jour).
public class TableauDeBord
{
    public DateTime Jour { get; set; }

    public int TotalChambres { get; set; }
    public int ChambresEnMaintenance { get; set; }
    public int ChambresHorsMaintenance { get; set; }
    public int ChambresOccupees { get; set; }
    public int ChambresLibres { get; set; }
    public double TauxOccupation { get; set; }

    public List<Reservation> ArriveesDuJour { get; set; } = new List<Reservation>();
    public List<Reservation> DepartsDuJour { get; set; } = new List<Reservation>();
    public List<Reservation> ProchainesArrivees { get; set; } = new List<Reservation>();

    public decimal ChiffreAffairesMoisEnCours { get; set; }
    public List<ChiffreAffairesMois> ChiffreAffaires6Mois { get; set; } = new List<ChiffreAffairesMois>();

    // Alertes detaillees
    public List<Reservation> ReservationsEnAttentePlus2Jours { get; set; } = new List<Reservation>();
    public List<AlerteMaintenance> ChambresMaintenancePlus7Jours { get; set; } = new List<AlerteMaintenance>();
    public List<AlerteTableauDeBord> Alertes { get; set; } = new List<AlerteTableauDeBord>();
}

public class ChiffreAffairesMois
{
    public int Annee { get; set; }
    public int Mois { get; set; }
    public string Libelle { get; set; }
    public decimal Montant { get; set; }
}

public class AlerteMaintenance
{
    public int ChambreId { get; set; }
    public string ChambreNumero { get; set; }
    public DateTime DateDebut { get; set; }
    public DateTime DateFin { get; set; }
    public string Motif { get; set; }
    public int JoursEcoules { get; set; }
}

public class AlerteTableauDeBord
{
    public string Categorie { get; set; }
    public string Reference { get; set; }
    public string Message { get; set; }
    public string Detail { get; set; }
    public string Severite { get; set; } // "Danger", "Warning", "Info"
}
