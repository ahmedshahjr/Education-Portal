using System.Globalization;
using System.Text;

namespace EducationPortal.Infrastructure.Documents.FeeInvoices;

/// <summary>
/// The text of the QR code on a Saudi simplified tax invoice (ZATCA Phase 1): five tag-length-value fields (seller, VAT number,
/// time, total with VAT, VAT), each value in UTF-8 with a one-byte length, the whole written in Base64.
/// </summary>
public static class ZatcaQrPayload
{
    private const int MaxValueBytes = byte.MaxValue;

    public static string Encode(string sellerName, string vatNumber, DateTimeOffset issuedAt, decimal totalWithVat, decimal vat)
    {
        string[] values =
        [
            sellerName,
            vatNumber,
            issuedAt.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
            totalWithVat.ToString("0.00", CultureInfo.InvariantCulture),
            vat.ToString("0.00", CultureInfo.InvariantCulture),
        ];

        using var bytes = new MemoryStream();
        for (var index = 0; index < values.Length; index++)
        {
            var value = Fit(values[index]);
            bytes.WriteByte((byte)(index + 1));
            bytes.WriteByte((byte)value.Length);
            bytes.Write(value);
        }

        return Convert.ToBase64String(bytes.ToArray());
    }

    /// <summary>The value's bytes, cut at a whole character when a very long name would not fit the one-byte length.</summary>
    private static byte[] Fit(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        if (bytes.Length <= MaxValueBytes)
        {
            return bytes;
        }

        var length = MaxValueBytes;
        while ((bytes[length] & 0xC0) == 0x80)
        {
            length--;
        }

        return bytes[..length];
    }
}
