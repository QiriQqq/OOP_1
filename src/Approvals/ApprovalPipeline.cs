public sealed record ApprovalRequest(Department Department, SalariedEmployee Employee, double ProposedSalary, double PayrollLimit, double DirectorSalaryLimit);
public sealed record ApprovalResult(bool Approved, string Stage, string Reason);
public interface IApprovalHandler
{
    IApprovalHandler SetNext(IApprovalHandler next);
    ApprovalResult Handle(ApprovalRequest request);
}
public abstract class ApprovalHandler : IApprovalHandler
{
    private IApprovalHandler? _next;
    protected abstract string Stage { get; }
    protected abstract string? Check(ApprovalRequest request);
    public IApprovalHandler SetNext(IApprovalHandler next) { _next = next ?? throw new ArgumentNullException(nameof(next)); return next; }
    public ApprovalResult Handle(ApprovalRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        string? reason = Check(request);
        if (reason != null) return new(false, Stage, reason);
        return _next?.Handle(request) ?? new(true, "Согласовано", "Приказ прошёл все этапы");
    }
}
public sealed class DepartmentHeadApproval : ApprovalHandler
{
    protected override string Stage => "Руководитель отдела";
    protected override string? Check(ApprovalRequest r) => r.Department.Contains(r.Employee) ? null : "Сотрудник не относится к отделу";
}
public sealed class HrApproval : ApprovalHandler
{
    protected override string Stage => "Кадры";
    protected override string? Check(ApprovalRequest r) => r.ProposedSalary >= SalariedEmployee.MIN_SALARY ? null : "Оклад ниже минимально допустимого";
}
public sealed class AccountingApproval : ApprovalHandler
{
    protected override string Stage => "Бухгалтерия";
    protected override string? Check(ApprovalRequest r)
    {
        // Текущая выплата вычитается, только если она уже входит в фонд этого отдела.
        double current = r.Department.Contains(r.Employee) ? r.Department.PaymentFor(r.Employee) : 0;
        double proposed = r.Employee.PaymentForSalary(r.ProposedSalary, r.Department.BonusPolicy);
        return r.Department.TotalPayroll() - current + proposed <= r.PayrollLimit ? null : "Превышен лимит фонда оплаты труда";
    }
}
public sealed class DirectorApproval : ApprovalHandler
{
    protected override string Stage => "Директор";
    protected override string? Check(ApprovalRequest r) => r.ProposedSalary <= r.DirectorSalaryLimit ? null : "Оклад превышает полномочия директора";
}
public static class ApprovalPipeline
{
    public static IApprovalHandler CreateDefault()
    {
        var head = new DepartmentHeadApproval();
        head.SetNext(new HrApproval()).SetNext(new AccountingApproval()).SetNext(new DirectorApproval());
        return head;
    }
}