using QRCoder;

namespace HotelReservation.Data.Services;

// Proprietaire : TACHE 3
// QR code du numero de reservation, sous forme d'octets PNG.
public class QrCodeService
{
    public byte[] GenererPng(string contenu)
    {
        if (string.IsNullOrWhiteSpace(contenu)) contenu = "RES-INCONNU";
        return PngByteQRCodeHelper.GetQRCode(contenu, QRCodeGenerator.ECCLevel.Q, 8);
    }
}
