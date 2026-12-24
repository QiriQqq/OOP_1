using Xunit;
public class ApprovalPipelineTests
{
    private static (Department,SalariedEmployee) Setup()
    {
        var e=new SalariedEmployee("Сидоров Сидор Сидорович",new Position("Инженер"),new Grade("Middle",2),new WorkFormat("Офис",false),40,DateTime.Today,"Окладный",500,50000,new NoBonus());
        var d=new Department(1); d.Hire(e); return (d,e);
    }
    private static ApprovalResult Run(double salary=55000,double limit=200000,double director=100000,bool remove=false)
    {
        var (d,e)=Setup(); if(remove)d.Fire(e.Id);
        return ApprovalPipeline.CreateDefault().Handle(new ApprovalRequest(d,e,salary,limit,director));
    }
    [Fact] public void Full_chain_approves() => Assert.True(Run().Approved);
    [Fact] public void Head_rejects_non_department_employee() => Assert.Equal("Руководитель отдела",Run(remove:true).Stage);
    [Fact] public void Hr_rejects_low_salary() => Assert.Equal("Кадры",Run(salary:10000).Stage);
    [Fact] public void Accounting_rejects_excess_payroll() => Assert.Equal("Бухгалтерия",Run(salary:70000,limit:60000).Stage);
    [Fact] public void Accounting_counts_bonus_of_proposed_salary()
    {
        var (d, e) = Setup(); d.SetBonusPolicy(new PercentBonus(10));
        var result = ApprovalPipeline.CreateDefault().Handle(new ApprovalRequest(d, e, 60000, 65000, 100000));
        Assert.Equal("Бухгалтерия", result.Stage);
    }
    private sealed class RejectAll : ApprovalHandler
    {
        protected override string Stage => "Служба безопасности";
        protected override string? Check(ApprovalRequest request) => "Отказ";
    }
    [Fact] public void New_link_and_order_are_set_at_assembly()
    {
        var (d, e) = Setup();
        var head = new RejectAll(); head.SetNext(new HrApproval());
        var result = head.Handle(new ApprovalRequest(d, e, 10000, 200000, 100000));
        Assert.Equal("Служба безопасности", result.Stage);
    }
    [Fact] public void Director_rejects_salary_above_limit() => Assert.Equal("Директор",Run(salary:150000,limit:300000,director:100000).Stage);
}