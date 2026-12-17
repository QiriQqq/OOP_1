public abstract class EmployeeState
{
    public abstract string Name { get; }
    public virtual bool IsEmployed => false;

    public virtual double CalculateBonus(IBonusPolicy policy, double basePayment) => 0;

    public virtual EmployeeState Hire() => throw Forbidden("принять на работу");
    public virtual EmployeeState CompleteProbation() => throw Forbidden("перевести в штат");
    public virtual EmployeeState GoOnLeave() => throw Forbidden("отправить в отпуск");
    public virtual EmployeeState ReturnFromLeave() => throw Forbidden("вернуть из отпуска");
    public virtual EmployeeState Dismiss() => throw Forbidden("уволить");

    private InvalidOperationException Forbidden(string action)
    {
        return new InvalidOperationException($"Нельзя {action} сотрудника в статусе «{Name}»");
    }
}

public sealed class CandidateState : EmployeeState
{
    public override string Name => "кандидат";

    public override EmployeeState Hire() => new ProbationState();
}

public sealed class ProbationState : EmployeeState
{
    public override string Name => "испытательный срок";
    public override bool IsEmployed => true;

    public override EmployeeState CompleteProbation() => new StaffState();
    public override EmployeeState Dismiss() => new DismissedState();
}

public sealed class StaffState : EmployeeState
{
    public override string Name => "в штате";
    public override bool IsEmployed => true;

    public override double CalculateBonus(IBonusPolicy policy, double basePayment) =>
        policy.CalculateBonus(basePayment);

    public override EmployeeState GoOnLeave() => new OnLeaveState();
    public override EmployeeState Dismiss() => new DismissedState();
}

public sealed class OnLeaveState : EmployeeState
{
    public override string Name => "в отпуске";
    public override bool IsEmployed => true;

    public override EmployeeState ReturnFromLeave() => new StaffState();
}

public sealed class DismissedState : EmployeeState
{
    public override string Name => "уволен";
}
