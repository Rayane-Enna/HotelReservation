using System.ComponentModel.DataAnnotations;

namespace HotelReservation.Web.Models;

// TACHE 3 : formulaires des reservations cote client.
public class CreateReservationViewModel
{
    public int ChambreId { get; set; }
    public string ChambreNumero { get; set; }
    public string TypeNom { get; set; }
    public int Capacite { get; set; }
    public decimal PrixTotal { get; set; }
    public int NbNuits { get; set; }

    [Display(Name = "Date d'arrivée")]
    [Required(ErrorMessage = "La date d'arrivée est obligatoire.")]
    public string Arrivee { get; set; }

    [Display(Name = "Date de départ")]
    [Required(ErrorMessage = "La date de départ est obligatoire.")]
    public string Depart { get; set; }

    [Display(Name = "Nombre de personnes")]
    [Range(1, 20, ErrorMessage = "Le nombre de personnes doit être au moins 1.")]
    public int NbPersonnes { get; set; } = 1;
}

public class MesReservationsViewModel
{
    public HotelReservation.Data.Common.PageResult<HotelReservation.Data.Models.Reservation> Resultat { get; set; }
    public string Statut { get; set; }
}
