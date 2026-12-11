namespace TelegramBot.Contracts;

public class TransactionDto
{
    public string Shop { get; set; }
    public DateOnly Date { get; set; }
    public MoneyDTO Total { get; set; }
    public List<MoneyTransferDTO> Positions { get; set; }
}