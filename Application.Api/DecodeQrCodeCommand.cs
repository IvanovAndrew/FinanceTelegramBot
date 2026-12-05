using Application.Core;
using Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Api;

public record DecodeQrCodeCommand(byte[]? ImageBytes) : IRequest<Result<string>>;

public class DecodeQrCodeCommandHandler(IQRCodeDecoder qrCodeDecoder, ILogger<DecodeQrCodeCommandHandler> logger)
    : IRequestHandler<DecodeQrCodeCommand, Result<string>>
{
    public Task<Result<string>> Handle(DecodeQrCodeCommand request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var decodeResult = qrCodeDecoder.Decode(request.ImageBytes);
        
        if (!decodeResult.IsSuccess)
        {
            logger.LogError("Failed to decode QR code");
            return Task.FromResult(Result<string>.Failure("Failed to decode QR code"));
        }
        else
        {
            logger.LogInformation("QR code decoded successfully with text: {DecodedText}", decodeResult.Value);
        }
        
        return Task.FromResult(decodeResult);
    }
}