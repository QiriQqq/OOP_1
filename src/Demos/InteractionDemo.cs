static class InteractionDemo
{
    public static void Run()
    {
        var engineer = new Position("Инженер");
        var middle = new Grade("Middle", 2);
        var office = new WorkFormat("Офис", false);
        var hireDate = new DateTime(2022, 4, 1);

        SalariedEmployee Create(string name, double salary, EmployeeState? state = null) =>
            new(name, engineer, middle, office, 40, hireDate, "Окладный", 500, salary, new NoBonus(), state);

        var department = new Department(3);
        var ivanov = Create("Иванов Иван Иванович", 60000);
        var petrova = Create("Петрова Анна Сергеевна", 40000);


        PrintHeader("1. Наблюдатель и событийная шина");
        var bus = new EventBus();
        var journal = new OrderJournalSubscriber();
        var recalculation = new PayrollRecalculationSubscriber(department, bus);
        using var accounting = new AccountingNotificationSubscriber(bus);
        var report = new DepartmentReport(department);

        department.EmployeeChanged += (_, _) => throw new InvalidOperationException("сбой подписчика");
        department.EmployeeChanged += journal.Handle;
        department.EmployeeChanged += recalculation.Handle;

        department.Hire(ivanov);
        department.Hire(petrova);
        ivanov.RaiseSalary(10);

        Console.WriteLine("Журнал приказов (один подписчик бросает исключение, остальные работают):");
        foreach (var entry in journal.Entries)
            Console.WriteLine($"  {entry.ChangeType}: {entry.EmployeeName}, {entry.PreviousValue:0.##} -> {entry.NewValue:0.##}");
        Console.WriteLine($"Пересчитанный фонд: {recalculation.LastPayroll:0.00}");
        Console.WriteLine($"Бухгалтерия получила уведомлений: {accounting.Notifications.Count}");


        PrintHeader("2. Посредник: форма найма");
        var ranges = new Dictionary<string, SalaryRange> { ["Инженер"] = new(30000, 100000) };
        var form = new HiringFormMediator(department, ranges, data =>
            new SalariedEmployee("Сидоров Сидор Сидорович", new Position(data.Position), middle, office,
                data.HoursPerWeek, hireDate, "Окладный", 500, data.Salary, new NoBonus(), new CandidateState()));

        PrintButton("Пустая форма", form);
        form.PositionField.Change("Инженер");
        PrintButton("Выбрана должность", form);
        form.SalaryField.Change(150000);
        PrintButton("Оклад 150000 (вне диапазона)", form);
        form.SalaryField.Change(50000);
        PrintButton("Оклад 50000", form);
        form.ScheduleField.Change(70);
        PrintButton("График 70 часов", form);
        form.ScheduleField.Change(40);
        PrintButton("График 40 часов", form);
        Console.WriteLine($"Нажатие кнопки: {(form.SubmitButton.Click() ? "сотрудник принят" : "отказ")}");
        PrintButton("Свободных ставок не осталось", form);
        Console.WriteLine($"Статус нового сотрудника: {department.Last().State.Name}");


        PrintHeader("3. Цепочка обязанностей: согласование приказа");
        var pipeline = ApprovalPipeline.CreateDefault();
        var outsider = Create("Орлов Олег Олегович", 45000);
        PrintApproval(pipeline, "Сотрудник из другого отдела", new(department, outsider, 50000, 200000, 100000));
        PrintApproval(pipeline, "Оклад 10000", new(department, ivanov, 10000, 200000, 100000));
        PrintApproval(pipeline, "Оклад 120000", new(department, ivanov, 120000, 200000, 100000));
        PrintApproval(pipeline, "Оклад 110000 при большом фонде", new(department, ivanov, 110000, 300000, 100000));
        PrintApproval(pipeline, "Оклад 70000", new(department, ivanov, 70000, 200000, 100000));
        Console.WriteLine($"Согласование не меняет оклад: {ivanov.Salary:0.00}");


        PrintHeader("4. Хранитель: пересмотр окладов с откатом");
        var history = new PayrollRevisionHistory();
        var manager = new PayrollRevisionManager(department, history);
        PrintPayroll("До пересмотра", department, history);

        bool applied = manager.ApplyRaise(20, 200000);
        PrintPayroll($"Повышение на 20% ({Verdict(applied)})", department, history);
        history.Rollback(department);
        PrintPayroll("Ручной откат", department, history);

        int before = accounting.Notifications.Count;
        applied = manager.ApplyRaise(50, 200000);
        PrintPayroll($"Повышение на 50% ({Verdict(applied)})", department, history);
        Console.WriteLine($"Уведомлений бухгалтерии за отменённый пересмотр: {accounting.Notifications.Count - before}");


        PrintHeader("5. Представление: отчёт по отделу");
        foreach (var row in report.Rows)
            Console.WriteLine($"[{row.EmployeeId}] {row.FullName}, {row.Position}, {row.Grade}, {row.Payment:0.00}");

        report.Dispose();
        int refreshCount = report.RefreshCount;
        ivanov.RaiseSalary(5);
        Console.WriteLine($"После Dispose отчёт не обновляется: {report.RefreshCount == refreshCount}");

        // Кто подписался, тот и отписывается.
        department.EmployeeChanged -= journal.Handle;
        department.EmployeeChanged -= recalculation.Handle;
        accounting.Dispose();
        int received = accounting.Notifications.Count;
        ivanov.RaiseSalary(5);
        Console.WriteLine($"После отписки от шины бухгалтерия не получает уведомлений: {accounting.Notifications.Count == received}");
    }

    private static void PrintHeader(string title) => Console.WriteLine($"\u001b[32m\n{title}\u001b[0m");

    private static void PrintButton(string stage, HiringFormMediator form) =>
        Console.WriteLine($"{stage}: кнопка {(form.SubmitButton.IsEnabled ? "доступна" : "недоступна")}");

    private static void PrintApproval(IApprovalHandler pipeline, string title, ApprovalRequest request)
    {
        ApprovalResult result = pipeline.Handle(request);
        string verdict = result.Approved ? "согласовано" : $"отказ на этапе «{result.Stage}»";
        Console.WriteLine($"{title}: {verdict}. {result.Reason}");
    }

    private static void PrintPayroll(string stage, Department department, PayrollRevisionHistory history) =>
        Console.WriteLine($"{stage}: фонд {department.TotalPayroll():0.00}, снимков в истории {history.Count}");

    private static string Verdict(bool applied) => applied ? "принято" : "откатано из-за лимита";
}
