using Domain;

namespace Application.Core;

public interface IQRCodeDecoder
{
    Result<string> Decode(byte[]? bytes);
}