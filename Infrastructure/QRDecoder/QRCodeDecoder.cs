using Application.Core;
using Domain;
using SkiaSharp;
using ZXing;
using ZXing.Common;
using ZXing.SkiaSharp;

namespace Infrastructure.QRDecoder;

public class QRCodeDecoder : IQRCodeDecoder
{
    private static readonly BarcodeReader Reader = new()
    {
        AutoRotate = true,
        Options = new DecodingOptions
        {
            TryHarder = true,
            PossibleFormats = [BarcodeFormat.QR_CODE]
        }
    };
    
    public Result<string> Decode(byte[]? bytes)
    {
        if (bytes is null || bytes.Length == 0)
        {
            return Result<string>.Failure("Image bytes are empty.");
        }

        try
        {
            using var bitmap = SKBitmap.Decode(bytes);
            if (bitmap is null)
            {
                return Result<string>.Failure("Invalid image format.");
            }

            var result = Reader.Decode(bitmap);
            if (result is null || string.IsNullOrWhiteSpace(result.Text))
            {
                return Result<string>.Failure("QR code not found or could not be decoded.");
            }

            return Result<string>.Success(result.Text);
        }
        catch (Exception ex)
        {
            return Result<string>.Failure(ex.Message);
        }
    }
}