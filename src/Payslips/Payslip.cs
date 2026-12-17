using System.Text;

public sealed record PayslipLine(string Name, decimal Amount);

public sealed class Payslip
{
    public string Title { get; }
    public string EmployeeName { get; }
    public IReadOnlyList<PayslipLine> Earnings { get; }
    public IReadOnlyList<PayslipLine> Deductions { get; }
    public decimal GrossPayment => Earnings.Sum(line => line.Amount);
    public decimal TotalDeductions => Deductions.Sum(line => line.Amount);
    public decimal NetPayment => GrossPayment - TotalDeductions;

    public Payslip(
        string title, string employeeName,
        IEnumerable<PayslipLine> earnings, IEnumerable<PayslipLine> deductions)
    {
        Title = title;
        EmployeeName = employeeName;
        Earnings = Array.AsReadOnly(earnings.ToArray());
        Deductions = Array.AsReadOnly(deductions.ToArray());
        if (NetPayment < 0m)
            throw new InvalidOperationException("Удержания не могут превышать начисления");
    }

    public override string ToString()
    {
        var text = new StringBuilder();
        text.AppendLine($"{Title}: {EmployeeName}");
        text.AppendLine("Начисления:");
        foreach (PayslipLine line in Earnings)
            text.AppendLine($"  {line.Name}: {line.Amount:0.00}");
        text.AppendLine("Удержания:");
        foreach (PayslipLine line in Deductions)
            text.AppendLine($"  {line.Name}: {line.Amount:0.00}");
        text.Append($"Итого к выплате: {NetPayment:0.00}");
        return text.ToString();
    }
}

public static class PayslipLines
{
    public static List<PayslipLine> Earnings(Employee employee, string baseName, IBonusPolicy? departmentPolicy)
    {
        decimal basePayment = Convert.ToDecimal(employee.BasePayment);
        decimal bonus = Convert.ToDecimal(employee.CalculatePayment(departmentPolicy)) - basePayment;

        var lines = new List<PayslipLine> { new PayslipLine(baseName, basePayment) };
        if (bonus > 0m)
            lines.Add(new PayslipLine("Премия", bonus));
        return lines;
    }

    public static List<PayslipLine> Taxes(decimal grossPayment, IPayrollSettings settings)
    {
        PayrollCalculation calculation = new PayrollCalculator(settings).Calculate(grossPayment);
        return new List<PayslipLine>
        {
            new PayslipLine("Подоходный налог", calculation.IncomeTax),
            new PayslipLine("Социальный взнос", calculation.SocialContribution)
        };
    }
}
