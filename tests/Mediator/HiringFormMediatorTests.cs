using Xunit;
public class HiringFormMediatorTests
{
    private static SalariedEmployee Factory(HiringFormData d) => new("Петров Пётр Петрович",new Position(d.Position),new Grade("Junior",1),new WorkFormat("Офис",false),d.HoursPerWeek,DateTime.Today,"Окладный",500,d.Salary,new NoBonus(),new CandidateState());
    private static HiringFormMediator Form(Department d) => new(d,new Dictionary<string,SalaryRange>{{"Инженер",new(30000,100000)}},Factory);
    [Fact] public void Button_enabled_for_valid_form()
    {
        var f=Form(new Department(1)); f.PositionField.Change("Инженер"); f.SalaryField.Change(50000); f.ScheduleField.Change(40); Assert.True(f.SubmitButton.IsEnabled);
    }
    [Fact] public void Invalid_salary_disables_button()
    {
        var f=Form(new Department(1)); f.PositionField.Change("Инженер"); f.SalaryField.Change(20000); Assert.False(f.SubmitButton.IsEnabled);
    }
    [Fact] public void Invalid_schedule_disables_button()
    {
        var f=Form(new Department(1)); f.PositionField.Change("Инженер"); f.SalaryField.Change(50000); f.ScheduleField.Change(70); Assert.False(f.SubmitButton.IsEnabled);
    }
    [Fact] public void No_free_seat_disables_button()
    {
        var f=Form(new Department(0)); f.PositionField.Change("Инженер"); f.SalaryField.Change(50000); Assert.False(f.SubmitButton.IsEnabled);
    }
    [Fact] public void Submit_hires_employee()
    {
        var d=new Department(1); var f=Form(d); f.PositionField.Change("Инженер"); f.SalaryField.Change(50000); Assert.True(f.SubmitButton.Click()); Assert.Single(d); Assert.IsType<ProbationState>(d.Single().State);
    }
}