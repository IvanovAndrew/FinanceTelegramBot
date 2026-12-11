using Domain;
using Domain.Services;

namespace Application.Core.Services;

public interface IFinancialPeriodStrategy
{
    FinancialPeriod GetPeriod(IEnumerable<Income> incomes, DateTime now);
}

public class FinancialPeriodStrategy(ISalaryScheduleProvider salaryScheduleProvider, ISalaryDayService salaryDayService, ISpendingDayPolicy spendingDayPolicy) : IFinancialPeriodStrategy
{
    public FinancialPeriod GetPeriod(IEnumerable<Income> incomes, DateTime now)
    {
        var salarySchedule = salaryScheduleProvider.GetFrom(incomes);
        var salaryDay = salaryDayService.GetSalaryDay(salarySchedule.SalaryDay);

        return new FinancialPeriod(
            DateOnly.FromDateTime(now),
            salaryDay,
            spendingDayPolicy.CanInclude(now));
    }
}