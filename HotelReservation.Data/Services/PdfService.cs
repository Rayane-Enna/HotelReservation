using System.Globalization;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using QuestPDF;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace HotelReservation.Data.Services;

// Proprietaire : TACHE 3
// Bon de reservation A4 avec QR code, genere avec QuestPDF (licence Community).
public class PdfService
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    static PdfService()
    {
        Settings.License = LicenseType.Community;
    }

    public string GenererBonReservation(Reservation r, Client c)
    {
        if (r == null) throw new ArgumentNullException(nameof(r));
        if (c == null) throw new ArgumentNullException(nameof(c));

        byte[] qr = new QrCodeService().GenererPng(r.CodeReservation);
        string chemin = Path.Combine(Chemins.DossierPdf, "bon_" + r.CodeReservation + ".pdf");

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(20);
                page.DefaultTextStyle(x => x.FontSize(11));

                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text("HOTEL").FontSize(20).Bold();
                    col.Item().AlignCenter().Text("Bon de reservation").FontSize(15).SemiBold();
                    col.Item().PaddingBottom(10).AlignCenter().Text("Code : " + r.CodeReservation).Bold();
                });

                page.Content().Column(col =>
                {
                    col.Item().Border(1).Padding(10).Row(row =>
                    {
                        row.RelativeItem().Column(c1 =>
                        {
                            c1.Item().Text("Client").Bold();
                            c1.Item().Text((c.Prenom ?? "") + " " + (c.Nom ?? ""));
                            c1.Item().Text(c.Email ?? "");
                            c1.Item().Text(c.Telephone ?? "");
                        });
                        row.ConstantItem(120).AlignRight().Image(qr);
                        row.ConstantItem(10);
                    });

                    col.Item().PaddingTop(12).Text("Sejour").Bold().FontSize(13);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(3);
                        });
                        Ligne(table, "Chambre", (r.ChambreNumero ?? "") + " (" + (r.TypeNom ?? "") + ")");
                        Ligne(table, "Arrivee", r.DateArrivee.ToString("dd/MM/yyyy"));
                        Ligne(table, "Depart", r.DateDepart.ToString("dd/MM/yyyy"));
                        Ligne(table, "Nuits", r.NbNuits.ToString(CultureInfo.InvariantCulture));
                        Ligne(table, "Personnes", r.NbPersonnes.ToString(CultureInfo.InvariantCulture));
                        Ligne(table, "Prix total", r.PrixTotal.ToString("0.00", Fr) + " DH");
                        Ligne(table, "Total paye", r.TotalPaye.ToString("0.00", Fr) + " DH");
                        Ligne(table, "Reste a payer", r.ResteAPayer.ToString("0.00", Fr) + " DH");
                        Ligne(table, "Statut", r.Statut ?? "");
                    });

                    col.Item().PaddingTop(10).AlignCenter().Text("Scannez le QR code pour retrouver cette reservation.")
                        .FontSize(9).Italic();
                });

                page.Footer().AlignCenter().Text("Edite le " + DateTime.Now.ToString("dd/MM/yyyy HH:mm", Fr));
            });
        }).GeneratePdf(chemin);

        Logger.Info("Bon PDF genere : " + chemin);
        return chemin;
    }

    private static void Ligne(TableDescriptor table, string libelle, string valeur)
    {
        table.Cell().Text(libelle).Bold();
        table.Cell().Text(valeur);
    }
}
