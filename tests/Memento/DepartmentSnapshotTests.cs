using Xunit;
public class DepartmentSnapshotTests
{
    private static SalariedEmployee E(string name,double salary)=>new(name,new Position("Инженер"),new Grade("Middle",2),new WorkFormat("Офис",false),40,DateTime.Today,"Окладный",500,salary,new NoBonus());
    [Fact] public void Snapshot_is_independent_and_restores_salary()
    {
        var d=new Department(2); var e=E("Иванов Иван Иванович",50000); d.Hire(e); var h=new PayrollRevisionHistory(); h.Save(d); e.RaiseSalary(50); Assert.True(h.Rollback(d)); Assert.Equal(50000,e.Salary);
    }
    [Fact] public void Mass_raise_rolls_back_when_payroll_limit_exceeded()
    {
        var d=new Department(2); var e1=E("Иванов Иван Иванович",50000); var e2=E("Петров Пётр Петрович",60000); d.Hire(e1); d.Hire(e2);
        var m=new PayrollRevisionManager(d,new PayrollRevisionHistory()); Assert.False(m.ApplyRaise(20,120000)); Assert.Equal(50000,e1.Salary); Assert.Equal(60000,e2.Salary);
    }
    [Fact] public void Series_of_changes_is_rolled_back_to_initial_values()
    {
        var d=new Department(2); var e1=E("Иванов Иван Иванович",50000); var e2=E("Петров Пётр Петрович",60000); d.Hire(e1); d.Hire(e2);
        var initial=(e1.Salary,e2.Salary,d.TotalPayroll()); var snapshot=d.CreateSnapshot();
        e1.RaiseSalary(10); e2.RaiseSalary(20); e1.RaiseSalary(5);
        d.RestoreSnapshot(snapshot);
        Assert.Equal(initial,(e1.Salary,e2.Salary,d.TotalPayroll()));
    }
    [Fact] public void Snapshot_of_another_department_is_rejected_and_kept()
    {
        var first=new Department(1); var second=new Department(1); var h=new PayrollRevisionHistory(); h.Save(first);
        Assert.Throws<ArgumentException>(()=>h.Rollback(second)); Assert.Equal(1,h.Count);
    }
    [Fact] public void Successful_revision_can_be_rolled_back()
    {
        var d=new Department(1); var e=E("Иванов Иван Иванович",50000); d.Hire(e); var h=new PayrollRevisionHistory(); var m=new PayrollRevisionManager(d,h);
        Assert.True(m.ApplyRaise(10,100000)); Assert.Equal(55000,e.Salary); Assert.True(h.Rollback(d)); Assert.Equal(50000,e.Salary);
    }
}