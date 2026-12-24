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
    [Fact] public void All_three_subscribers_stop_receiving_after_unsubscribe()
    {
        var d = new Department(2); var bus = new EventBus(); var journal = new OrderJournalSubscriber();
        var payroll = new PayrollRecalculationSubscriber(d, bus); var accounting = new AccountingNotificationSubscriber(bus);
        d.EmployeeChanged += journal.Handle; d.EmployeeChanged += payroll.Handle;
        var e = Create(); d.Hire(e);
        double lastPayroll = payroll.LastPayroll;

        d.EmployeeChanged -= journal.Handle; d.EmployeeChanged -= payroll.Handle; accounting.Dispose();
        e.RaiseSalary(10);
        bus.Publish(new PayrollRecalculatedEvent(1, DateTime.UtcNow));

        Assert.Single(journal.Entries);
        Assert.Equal(lastPayroll, payroll.LastPayroll);
        Assert.Single(accounting.Notifications);
    }
    [Fact] public void Event_bus_delivers_to_every_subscriber_of_the_type_despite_failure()
    {
        var bus = new EventBus(); int first = 0, second = 0, other = 0;
        bus.Subscribe<PayrollRecalculatedEvent>(_ => throw new InvalidOperationException());
        bus.Subscribe<PayrollRecalculatedEvent>(_ => first++);
        bus.Subscribe<PayrollRecalculatedEvent>(_ => second++);
        bus.Subscribe<string>(_ => other++);
        bus.Publish(new PayrollRecalculatedEvent(10, DateTime.UtcNow));
        Assert.Equal(1, first); Assert.Equal(1, second); Assert.Equal(0, other);
    }
    [Fact] public void Report_follows_every_payment_change()
    {
        var d = new Department(2);
        var worker = new PieceworkEmployee("Петров Пётр Петрович", new Position("Монтажник"), new Grade("Middle", 2), new WorkFormat("Офис", false), 40, new DateTime(2024,1,1), "Сдельный", 500, 100, 10, new NoBonus());
        d.Hire(worker);
        using var report = new DepartmentReport(d);

        worker.AddUnits(5);
        Assert.Equal(1500.0, report.Rows[0].Payment);
        worker.SetBonusPolicy(new PercentBonus(10));
        Assert.Equal(1650.0, report.Rows[0].Payment);
        d.SetBonusPolicy(new PercentBonus(20));
        Assert.Equal(1800.0, report.Rows[0].Payment);
    }
    [Fact] public void Report_is_correct_after_dismissal_is_undone()
    {
        var d = new Department(1); var e = Create(); e.SetBonusPolicy(new PercentBonus(10)); d.Hire(e);
        using var report = new DepartmentReport(d);
        var command = new DismissCommand(d, e);
        command.Execute(); command.Undo();
        Assert.Equal(55000.0, report.Rows[0].Payment);
    }
    [Fact] public void Report_refreshes_on_department_changes()
    {
        var d=new Department(1); using var report=new DepartmentReport(d); d.Hire(Create()); Assert.Single(report.Rows);
    }
}