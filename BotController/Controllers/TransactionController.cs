using Application.Api;
using Domain;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using TelegramBot.Contracts;
using TelegramBot.Mappers;

namespace TelegramBot.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class TransactionController(IMediator mediator, ILogger<TransactionController> logger) : ControllerBase
{
    [HttpGet("get")]
    public async Task<Dictionary<DateOnly, List<TransactionDto>>> Get([FromQuery] string currency, [FromQuery] DateOnly startDate, [FromQuery] DateOnly endDate, CancellationToken cancellationToken)
    {
        logger.LogInformation("Getting transactions for {Currency} for period from {StartDate} to {EndDate}", currency, startDate, endDate);

        var data = await mediator.Send(new GetTransactionsApiCommand
        {
            StartDate = startDate,
            EndDate = endDate,
            Currency = Currency.Parse(currency)
        }, cancellationToken);
            
        return data.ToDictionary(
            x => x.Key, 
            x => x.Value.Incomes.Select(x => ShopExpensesMapper.ToDto(x)).Concat(
                                                x.Value.Outcomes.Select(x => ShopExpensesMapper.ToDto(x, negate:true))).ToList()
        );
    }
    
    [HttpPost("save")]
    public async Task<SaveResult> SaveTransaction([FromBody] MoneyTransferRequest moneyTransfer, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new SaveMoneyTransferApiCommand()
        {
            IsOutcome = moneyTransfer.IsOutcome,
            Date = moneyTransfer.Date,
            Category = moneyTransfer.Category,
            SubCategory = moneyTransfer.SubCategory,
            Shop = moneyTransfer.Shop,
            Description = moneyTransfer.Description,
            Amount = moneyTransfer.Amount, 
            Currency = moneyTransfer.Currency,
        }, cancellationToken);
        
        return result;
    }
    
    [HttpPost("import/yerevancity")]
    public async Task<SaveCheckDto> SaveTransaction([FromBody] YerevanCityCheckDTO yerevanCityCheckDto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await mediator.Send(new SaveYerevanCityReceiptCommand()
            {
                Date = yerevanCityCheckDto.Date,
                Barcode = yerevanCityCheckDto.Barcode
            }, cancellationToken);
        
            return SaveCheckMapper.ToDto(result);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error saving Yerevan City receipt");
            return new SaveCheckDto()
            {
                Success = false,
                Error = e.Message,
            };
        }
    }

    [HttpPost("import/fns/url")]
    public async Task<SaveCheckDto> SaveTransaction([FromBody] FnsURLDTO fnsUrldto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await mediator.Send(new SaveFnsCheckCommand() { Url = fnsUrldto.Url }, cancellationToken);
        
            return SaveCheckMapper.ToDto(result);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error saving FNS receipt");
            return new SaveCheckDto()
            {
                Success = false,
                Error = e.Message,
            };
        }
    }
    
    [HttpPost("import/fns/requisites")]
    public async Task<SaveCheckDto> SaveTransaction([FromBody] FnsRequisiteDTO fnsRequisiteDto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await mediator.Send(new SaveFnsCheckCommand()
            {
                DateTime = fnsRequisiteDto.DateTime,
                FiscalDocumentNumber = fnsRequisiteDto.FiscalDocumentNumber,
                FiscalDocumentSign = fnsRequisiteDto.FiscalDocumentSign,
                FiscalNumber = fnsRequisiteDto.FiscalNumber,
                TotalPrice = fnsRequisiteDto.TotalPrice
            }, cancellationToken);

            return SaveCheckMapper.ToDto(result);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error importing receipt");
            
            return new SaveCheckDto()
            {
                Success = false,
                Error = e.Message,
            };
        }
    }
    
    [HttpPost("import/fns/qr")]
    public async Task<SaveCheckDto> SaveTransactionFromQr(
        [FromBody] byte[]? imageBytes,
        CancellationToken cancellationToken)
    {
        try
        {
            var qrResult = await mediator.Send(new DecodeQrCodeCommand(imageBytes), cancellationToken);
            if (!qrResult.IsSuccess || string.IsNullOrWhiteSpace(qrResult.Value))
            {
                return new SaveCheckDto
                {
                    Success = false,
                    Error = qrResult.Error ?? "Failed to decode QR code from image."
                };
            }

            var saveResult = await mediator.Send(new SaveFnsCheckCommand
            {
                Url = qrResult.Value
            }, cancellationToken);

            return SaveCheckMapper.ToDto(saveResult);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error saving FNS receipt from QR code");
            return new SaveCheckDto
            {
                Success = false,
                Error = e.Message
            };
        }
    }
}