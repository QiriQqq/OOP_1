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
    [Fact] public void Director_rejects_salary_above_limit() => Assert.Equal("Директор",Run(salary:150000,limit:300000,director:100000).Stage);
}