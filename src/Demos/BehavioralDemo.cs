static class BehavioralDemo
{
    public static void Run()
    {
        IPayrollSettings payrollSettings = new PayrollSettings(0.13m, 0.03m);
        var engineer = new Position("Инженер");
        var middle = new Grade("Middle", 2);
        var office = new WorkFormat("Офис", false);
        var hireDate = new DateTime(2022, 4, 1);

        var salaried = new SalariedEmployee("Фёдоров Фёдор Фёдорович", engineer, middle, office,
            40, hireDate, "Окладный", 500, 60000, new NoBonus());
        var hourly = new HourlyEmployee("Алексеев Алексей Алексеевич", engineer, middle, office,
            35, hireDate, "Почасовой", 500, new NoBonus());


        Console.WriteLine("\u001b[32m1. Стратегия: расчёт премии отдела\u001b[0m");
        var department = new Department(5, new PercentBonus(10));
        department.Hire(salaried);
        department.Hire(hourly);
        Console.WriteLine($"Процент от оклада 10%: фонд отдела {department.TotalPayroll():0.00}");
        department.SetBonusPolicy(new FixedPlanBonus(8000, true));
        Console.WriteLine($"Фиксированная сумма за план: фонд отдела {department.TotalPayroll():0.00}");
        department.SetBonusPolicy(new LaborParticipationBonus(10000, 1.2));
        Console.WriteLine($"По КТУ 1,2: фонд отдела {department.TotalPayroll():0.00}");


        Console.WriteLine("\u001b[32m\n2. Состояние: жизненный цикл сотрудника\u001b[0m");
        var candidate = new SalariedEmployee("Григорьев Григорий Григорьевич", engineer, middle, office,
            40, hireDate, "Окладный", 500, 50000, new PercentBonus(10), new CandidateState());
        PrintState(candidate);
        candidate.Hire();
        PrintState(candidate);
        candidate.CompleteProbation();
        PrintState(candidate);
        candidate.GoOnLeave();
        PrintState(candidate);
        DemoConsole.TryAndReport(candidate.Dismiss, "увольнение во время отпуска");
        candidate.ReturnFromLeave();
        candidate.Dismiss();
        PrintState(candidate);
        DemoConsole.TryAndReport(candidate.Hire, "повторный приём уволенного");


        Console.WriteLine("\u001b[32m\n3. Команда: кадровые операции с отменой\u001b[0m");
        var development = new Department(5);
        var analytics = new Department(5);
        var newcomer = new SalariedEmployee("Дмитриев Дмитрий Дмитриевич", engineer, middle, office,
            40, hireDate, "Окладный", 500, 50000, new NoBonus(), new CandidateState());
        var history = new CommandHistory();
        history.Execute(new HireCommand(development, newcomer));
        PrintPosition("После приёма", newcomer, development, analytics);
        history.Execute(new MacroCommand(
            new TransferCommand(newcomer, development, analytics),
            new RaiseSalaryCommand(newcomer, 10)));
        PrintPosition("После составной команды «перевод с повышением»", newcomer, development, analytics);
        history.Execute(new DismissCommand(analytics, newcomer));
        PrintPosition("После увольнения", newcomer, development, analytics);
        history.UndoLast();
        PrintPosition("Отмена увольнения", newcomer, development, analytics);
        history.Undo(2);
        PrintPosition("Отмена ещё двух шагов", newcomer, development, analytics);


        Console.WriteLine("\u001b[32m\n4. Шаблонный метод: расчётный лист\u001b[0m");
        var payslipEmployee = new SalariedEmployee("Егоров Егор Егорович", engineer, middle, office,
            40, hireDate, "Окладный", 500, 60000, new PercentBonus(5));
        Console.WriteLine(new HourlyPayslipBuilder(payrollSettings).Build(hourly));
        Console.WriteLine(new SalariedPayslipBuilder(payrollSettings, 20000m).Build(payslipEmployee));


        Console.WriteLine("\u001b[32m\n5. Тот же расчётный лист через стратегию\u001b[0m");
        var composer = new PayslipComposer<SalariedEmployee>(
            new SalariedEarnings(), new TaxDeductions(payrollSettings));
        Console.WriteLine(composer.Build(payslipEmployee));
        composer.SetDeductions(new AdvanceDeductions(new TaxDeductions(payrollSettings), 20000m));
        Console.WriteLine("Тот же объект после замены правила удержаний:");
        Console.WriteLine(composer.Build(payslipEmployee));
    }

    private static void PrintState(Employee employee)
    {
        Console.WriteLine($"Статус: {employee.State.Name}; к начислению {employee.CalculatePayment():0.00}");
    }

    private static void PrintPosition(
        string stage, SalariedEmployee employee, Department development, Department analytics)
    {
        string place = development.Contains(employee) ? "разработка"
            : analytics.Contains(employee) ? "аналитика"
            : "вне отделов";
        Console.WriteLine($"{stage}: {employee.State.Name}, {place}, оклад {employee.Salary:0.00}");
    }
}
