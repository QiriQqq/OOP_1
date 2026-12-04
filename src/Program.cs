class Program
{
    static void Main()
    {
        // разовое создание payrollSettings
        IPayrollSettings payrollSettings = new PayrollSettings(0.13m, 0.03m);
        IEmployeeFactory employeeFactory = new EmployeeFactory();

        var engineer = new Position("Инженер");
        var analyst = new Position("Аналитик");
        var middle = new Grade("Middle", 2);
        var junior = new Grade("Junior", 1);
        var office = new WorkFormat("Офис", false);
        var remote = new WorkFormat("Удалённый", true);
        var hireDate = new DateTime(2022, 4, 1);

        Employee salaried = employeeFactory.Create(EmployeeTypes.Salaried,
            new EmployeeCreationData("Иванов Иван Иванович", engineer, middle, office,
                40, hireDate, "Окладный", 500, new PercentBonus(5), salary: 60000));
        Employee hourly = employeeFactory.Create(EmployeeTypes.Hourly,
            new EmployeeCreationData("Петров Пётр Петрович", analyst, junior, remote,
                35, hireDate, "Почасовой", 500, new NoBonus()));
        Employee contractor = employeeFactory.Create(EmployeeTypes.Contractor,
            new EmployeeCreationData("Сидоров Сидор Сидорович", engineer, middle, remote,
                30, hireDate, "Подрядчик", 500, new NoBonus(), actAmounts: new[] { 20000d, 15000d }));
        Employee piecework = employeeFactory.Create(EmployeeTypes.Piecework,
            new EmployeeCreationData("Орлов Олег Олегович", engineer, junior, office,
                40, hireDate, "Сдельный", 500, new NoBonus(), ratePerUnit: 250, unitsProduced: 120));


        Console.WriteLine("\u001b[32m1. Адаптер выгрузки внешней кадровой системы\u001b[0m");
        IEmployeeSource employeeSource = new EmployeeSourceAdapter(new ExternalHrSystem(0, new[]
        {
            new ExternalHrRow("  Кузнецов   Кирилл  Андреевич ", "20210315", 5500000),
            new ExternalHrRow("Морозова Мария Сергеевна", "20190901", 7200000)
        }));
        foreach (EmployeeRecord item in employeeSource.GetAll())
            Console.WriteLine($"{item.FullName}: принят {item.HireDate:d}, оклад {item.Salary:0.00}");
        TryAndReport(() => new EmployeeSourceAdapter(new ExternalHrSystem(2, Array.Empty<ExternalHrRow>())).GetAll(),
            "выгрузка при недоступной внешней системе");
        TryAndReport(() => new EmployeeSourceAdapter(new ExternalHrSystem(0, new[]
            { new ExternalHrRow("Тестов Тест Тестович", "01.04.2022", 3000000) })).GetAll(),
            "выгрузка с датой в чужом формате");


        Console.WriteLine("\u001b[32m\n2. Декораторы сервиса расчёта зарплаты\u001b[0m");
        var rateJournal = new InMemoryPayrollJournal();
        var rateClock = new ManualTimeProvider(new DateTime(2026, 12, 4, 9, 0, 0));
        var rateDirectory = new InMemoryPayrollRateDirectory(payrollSettings, 2);
        IPayrollRateService rateService =
            new LoggingPayrollRateService(
                new CachingPayrollRateService(
                    new RetryingPayrollRateService(rateDirectory, 3),
                    rateClock, TimeSpan.FromHours(1)),
                rateJournal);
        var payrollService = new PayrollService(rateService);
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            PayrollCalculation payrollResult = payrollService.Calculate(salaried);
            Console.WriteLine($"Расчёт {attempt}: начислено {payrollResult.GrossPayment:0.00}, к выплате {payrollResult.NetPayment:0.00}");
        }
        Console.WriteLine($"Обращений к справочнику ставок: {rateDirectory.RequestCount}");
        foreach (string entry in rateJournal.Entries)
            Console.WriteLine($"Журнал: {entry}");


        Console.WriteLine("\u001b[32m\n3. Компоновщик: организационная структура\u001b[0m");
        var company = new Division("Компания");
        var engineering = new Division("Разработка");
        var backend = new Division("Бэкенд");
        var analytics = new Division("Аналитика");
        backend.Add(new EmployeeNode(salaried));
        backend.Add(new EmployeeNode(contractor));
        engineering.Add(backend);
        engineering.Add(new EmployeeNode(piecework));
        analytics.Add(new EmployeeNode(hourly));
        company.Add(engineering);
        company.Add(analytics);
        foreach (IOrgNode node in new IOrgNode[] { company, engineering, backend, analytics })
            Console.WriteLine($"ФОТ узла «{node.Name}»: {node.PayrollFund():0.00}");
        TryAndReport(() => company.Add(company), "добавление подразделения в самого себя");
        TryAndReport(() => backend.Add(company), "добавление предка в потомки");


        Console.WriteLine("\u001b[32m\n4. Фасад приёма сотрудника\u001b[0m");
        var employeeRegistry = new EmployeeRegistry(employeeFactory);
        var agreementService = new AgreementService();
        var accessService = new AccessService();
        var onboarding = new EmployeeOnboardingFacade(
            new DocumentVerifier(), employeeRegistry, agreementService, accessService);
        var candidateData = new EmployeeCreationData("Новиков Николай Николаевич", analyst, middle, office,
            40, hireDate, "Окладный", 500, new NoBonus(), salary: 55000);
        HireResult hireResult = onboarding.Hire(new HireRequest(EmployeeTypes.Salaried, candidateData,
            new[] { "Паспорт", "СНИЛС", "ИНН" }, 55000m, "5/2, 09:00–18:00", 3));
        Console.WriteLine($"Принят: {hireResult.Employee.FullName}, оклад по договору {hireResult.Agreement.Salary:0.00}, " +
            $"доступ выдан: {accessService.HasAccess(hireResult.Employee.Id)}");
        TryAndReport(() => onboarding.Hire(new HireRequest(EmployeeTypes.Salaried, candidateData,
            new[] { "Паспорт" }, 55000m, "5/2, 09:00–18:00", 3)), "приём без полного комплекта документов");
        TryAndReport(() => onboarding.Hire(new HireRequest(EmployeeTypes.Salaried, candidateData,
            new[] { "Паспорт", "СНИЛС", "ИНН" }, 10000m, "5/2, 09:00–18:00", 3)), "приём с окладом ниже минимального");
        Console.WriteLine($"После отказов: записей сотрудников {employeeRegistry.All.Count}, договоров {agreementService.All.Count}");
        accessService.Grant(contractor);
        Console.WriteLine($"Прямое обращение к подсистеме: доступ у «{contractor.FullName}» выдан — {accessService.HasAccess(contractor.Id)}");


        Console.WriteLine("\u001b[32m\n5. Заместитель: личное дело и справочник должностей\u001b[0m");
        var personalFileSource = new InMemoryPersonalFileSource();
        personalFileSource.Add(salaried.Id, new[] { "Паспорт", "Трудовой договор" });
        IPersonalFile personalFile = new LazyPersonalFile(salaried.Id, personalFileSource);
        Console.WriteLine($"Загрузок личного дела до первого обращения: {personalFileSource.LoadCount}");
        Console.WriteLine($"Документы: {string.Join(", ", personalFile.Documents)}");
        Console.WriteLine($"Загрузок личного дела после первого обращения: {personalFileSource.LoadCount}");
        Console.WriteLine($"Документов при повторном обращении: {personalFile.Documents.Count}; загрузок: {personalFileSource.LoadCount}");

        var uncachedSource = new InMemoryPositionDirectory(new[] { engineer, analyst });
        for (int request = 0; request < 10; request++)
            uncachedSource.GetAll();
        var cachedSource = new InMemoryPositionDirectory(new[] { engineer, analyst });
        var positionClock = new ManualTimeProvider(new DateTime(2026, 12, 4, 9, 0, 0));
        var cachedDirectory = new CachingPositionDirectory(cachedSource, positionClock, TimeSpan.FromMinutes(10));
        for (int request = 0; request < 10; request++)
            cachedDirectory.GetAll();
        int loadsWithCache = cachedSource.LoadCount;
        positionClock.Advance(TimeSpan.FromMinutes(11));
        cachedDirectory.GetAll();
        Console.WriteLine("Обращений к справочнику должностей при 10 запросах:");
        Console.WriteLine($"  без кеша: {uncachedSource.LoadCount}");
        Console.WriteLine($"  с кешем:  {loadsWithCache}");
        Console.WriteLine($"  после истечения срока годности и ещё одного запроса: {cachedSource.LoadCount}");

    }

    private static void TryAndReport(Action action, string description)
    {
        try
        {
            action();
            Console.WriteLine($"Ошибка: {description} не была отклонена");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ожидаемое отклонение ({description}): {ex.Message}");
        }
    }
}
