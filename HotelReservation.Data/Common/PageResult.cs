namespace HotelReservation.Data.Common;

// Resultat d'une liste paginee (page commence a 1).
public class PageResult<T>
{
    public List<T> Items { get; set; } = new List<T>();
    public int Total { get; set; }
    public int Page { get; set; }
    public int Taille { get; set; }
    public int NbPages => Taille <= 0 ? 0 : (int)Math.Ceiling((double)Total / Taille);
}
