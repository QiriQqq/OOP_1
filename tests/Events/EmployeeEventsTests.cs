using Xunit;
public class EmployeeEventsTests
{
    private static SalariedEmployee Create() => new("Иванов Иван Иванович", new Position("Инженер"), new Grade("Middle", 2), new WorkFormat("Офис", false), 40, new DateTime(2024,1,1), "Окладный", 500, 50000, new NoBonus());
    [Fact] public void All_subscribers_receive_change_and_bus_notifies_accounting()
    {
        var d = new Department(3); var bus = new EventBus(); var journal = new OrderJournalSubscriber();
        var payroll = new PayrollRecalculationSubscriber(d,bus); using var accounting = new AccountingNotificationSubscriber(bus);
        d.EmployeeChanged += journal.Handle; d.EmployeeChanged += payroll.Handle; var e = Create(); d.Hire(e); e.RaiseSalary(10);
        Assert.Contains(journal.Entries,x=>x.ChangeType=="Изменение оклада"); Assert.Equal(d.TotalPayroll(),payroll.LastPayroll); Assert.NotEmpty(accounting.Notifications);
    }
    [Fact] public void Unsubscribed_observer_receives_nothing()
    {
        var d=new Department(1); var j=new OrderJournalSubscriber(); d.EmployeeChanged+=j.Handle; d.EmployeeChanged-=j.Handle; d.Hire(Create()); Assert.Empty(j.Entries);
    }
    [Fact] public void Throwing_observer_does_not_stop_others()
    {
        var d=new Department(1); var j=new OrderJournalSubscriber(); d.EmployeeChanged+=(_,_)=>throw new InvalidOperationException(); d.EmployeeChanged+=j.Handle; d.Hire(Create()); Assert.Single(j.Entries);
    }
    [Fact] public void Event_bus_delivers_to_matching_type()
    {
        var bus=new EventBus(); int count=0; bus.Subscribe<PayrollRecalculatedEvent>(_=>count++); bus.Publish(new PayrollRecalculatedEvent(10,DateTime.UtcNow)); Assert.Equal(1,count);
    }
    [Fact] public void Report_refreshes_on_department_changes()
    {
        var d=new Department(1); using var report=new DepartmentReport(d); d.Hire(Create()); Assert.Single(report.Rows);
    }
}