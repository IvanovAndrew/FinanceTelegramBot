namespace Domain;

public class Transaction
{
    public Shop Shop { get; init; }
    public DateOnly Date { get; init; }
    public Currency Currency => Positions.First().Amount.Currency;
    
    public Money Total => Positions.Aggregate(Money.Zero(Currency), (acc, m) => acc + m.Amount);
    
    
    public IReadOnlyCollection<IMoneyTransfer> Positions { get; init; }
}