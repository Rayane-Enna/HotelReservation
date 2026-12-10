using HotelReservation.Data.Common;
using HotelReservation.Data.Models;

namespace HotelReservation.Web.Models;

// Proprietaire : TACHE 2
// Modeles de vue pour le catalogue et la fiche detail d'une chambre.
public class ChambreCatalogueItemViewModel
{
    public Chambre Chambre { get; set; }
    public decimal? PrixSejour { get; set; }
    public int NbNuits { get; set; }
    public string ImageUrl => string.IsNullOrWhiteSpace(Chambre?.ImagePrincipale)
        ? null
        : "/images/chambres/" + Chambre.ImagePrincipale;
}

public class ChambresIndexViewModel
{
    public string Arrivee { get; set; }
    public string Depart { get; set; }
    public int NbPersonnes { get; set; } = 1;
    public int? TypeId { get; set; }
    public decimal? PrixMax { get; set; }
    public string Tri { get; set; } = "prix_asc";

    public bool RechercheParDates { get; set; }
    public int NbNuits { get; set; }
    public string MessageErreur { get; set; }

    public List<TypeChambre> Types { get; set; } = new List<TypeChambre>();
    public PageResult<ChambreCatalogueItemViewModel> Resultat { get; set; } = new PageResult<ChambreCatalogueItemViewModel>();
}

public class ChambreDetailsViewModel
{
    public Chambre Chambre { get; set; }
    public TypeChambre TypeChambre { get; set; }
    public List<Tarif> TarifsAVenir { get; set; } = new List<Tarif>();

    public string Arrivee { get; set; }
    public string Depart { get; set; }
    public int NbPersonnes { get; set; } = 1;
    public int NbNuits { get; set; }
    public decimal? PrixSejour { get; set; }
}
