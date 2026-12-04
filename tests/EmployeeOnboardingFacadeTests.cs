using NSubstitute;
using Xunit;

public class EmployeeOnboardingFacadeTests
{
    private static HireRequest CreateRequest(IReadOnlyList<string>? documents = null, decimal salary = 60000m)
    {
        return new HireRequest(
            EmployeeTypes.Salaried,
            TestData.CreationData(salary: 60000),
            documents ?? new[] { "Паспорт", "СНИЛС", "ИНН" },
            salary,
            "5/2, 09:00–18:00",
            3);
    }

    [Fact]
    public void Successful_hire_creates_record_agreement_and_access()
    {
        var registry = new EmployeeRegistry(new EmployeeFactory());
        var agreements = new AgreementService();
        var access = new AccessService();
        var facade = new EmployeeOnboardingFacade(new DocumentVerifier(), registry, agreements, access);

        HireResult result = facade.Hire(CreateRequest());

        Assert.Same(result.Employee, Assert.Single(registry.All));
        Assert.Same(result.Agreement, Assert.Single(agreements.All));
        Assert.Equal(result.Employee.Id, result.Agreement.EmployeeId);
        Assert.Equal(60000m, result.Agreement.Salary);
        Assert.True(access.HasAccess(result.Employee.Id));
    }

    [Fact]
    public void Missing_documents_leave_no_data_behind()
    {
        var registry = new EmployeeRegistry(new EmployeeFactory());
        var agreements = new AgreementService();
        var facade = new EmployeeOnboardingFacade(new DocumentVerifier(), registry, agreements, new AccessService());

        var exception = Assert.Throws<HiringException>(() => facade.Hire(CreateRequest(new[] { "Паспорт" })));

        Assert.Contains("СНИЛС", exception.Message);
        Assert.Empty(registry.All);
        Assert.Empty(agreements.All);
    }

    [Fact]
    public void Agreement_failure_removes_created_record()
    {
        var registry = new EmployeeRegistry(new EmployeeFactory());
        var agreements = new AgreementService();
        var access = new AccessService();
        var facade = new EmployeeOnboardingFacade(new DocumentVerifier(), registry, agreements, access);

        var exception = Assert.Throws<HiringException>(() => facade.Hire(CreateRequest(salary: 10000m)));

        Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
        Assert.Empty(registry.All);
        Assert.Empty(agreements.All);
    }

    [Fact]
    public void Access_failure_cancels_agreement_and_removes_record()
    {
        var registry = new EmployeeRegistry(new EmployeeFactory());
        var agreements = new AgreementService();
        var facade = new EmployeeOnboardingFacade(
            new DocumentVerifier(), registry, agreements, new FailingAccessService());

        var exception = Assert.Throws<HiringException>(() => facade.Hire(CreateRequest()));

        Assert.IsType<InvalidOperationException>(exception.InnerException);
        Assert.Empty(registry.All);
        Assert.Empty(agreements.All);
    }

    [Fact]
    public void Rollback_calls_compensating_operations_of_substitutes()
    {
        var documents = Substitute.For<IDocumentVerifier>();
        var registry = Substitute.For<IEmployeeRegistry>();
        var agreements = Substitute.For<IAgreementService>();
        var access = Substitute.For<IAccessService>();
        Employee employee = TestData.Salaried();
        EmploymentAgreement agreement = new EmploymentAgreementBuilder()
            .ForEmployee(employee).ForPosition(employee.Position).WithSalary(60000m)
            .WithWorkSchedule("5/2").WithProbationPeriod(3).Build();
        registry.Create(Arg.Any<string>(), Arg.Any<EmployeeCreationData>()).Returns(employee);
        agreements.Conclude(employee, 60000m, "5/2, 09:00–18:00", 3).Returns(agreement);
        access.When(x => x.Grant(employee)).Do(_ => throw new InvalidOperationException());
        var facade = new EmployeeOnboardingFacade(documents, registry, agreements, access);

        Assert.Throws<HiringException>(() => facade.Hire(CreateRequest()));

        access.Received(1).Revoke(employee);
        agreements.Received(1).Cancel(agreement);
        registry.Received(1).Delete(employee);
    }

    [Fact]
    public void Failed_document_check_does_not_touch_other_subsystems()
    {
        var documents = Substitute.For<IDocumentVerifier>();
        var registry = Substitute.For<IEmployeeRegistry>();
        var agreements = Substitute.For<IAgreementService>();
        var access = Substitute.For<IAccessService>();
        documents.When(x => x.Verify(Arg.Any<IReadOnlyList<string>>()))
            .Do(_ => throw new ArgumentException("Не хватает документов"));
        var facade = new EmployeeOnboardingFacade(documents, registry, agreements, access);

        Assert.Throws<HiringException>(() => facade.Hire(CreateRequest()));

        registry.DidNotReceive().Create(Arg.Any<string>(), Arg.Any<EmployeeCreationData>());
        agreements.DidNotReceive().Conclude(
            Arg.Any<Employee>(), Arg.Any<decimal>(), Arg.Any<string>(), Arg.Any<int>());
        access.DidNotReceive().Grant(Arg.Any<Employee>());
    }

    [Fact]
    public void Subsystem_can_be_used_directly_without_facade()
    {
        var access = new AccessService();
        Employee employee = TestData.Salaried();

        access.Grant(employee);

        Assert.True(access.HasAccess(employee.Id));
        access.Revoke(employee);
        Assert.False(access.HasAccess(employee.Id));
    }

    [Fact]
    public void Document_verifier_ignores_case_of_document_names()
    {
        new DocumentVerifier().Verify(new[] { "паспорт", "снилс", "инн" });
    }

    [Fact]
    public void Facade_rejects_null_dependencies_and_request()
    {
        var registry = new EmployeeRegistry(new EmployeeFactory());
        var facade = new EmployeeOnboardingFacade(
            new DocumentVerifier(), registry, new AgreementService(), new AccessService());

        Assert.Throws<ArgumentNullException>(() => new EmployeeOnboardingFacade(
            null!, registry, new AgreementService(), new AccessService()));
        Assert.Throws<ArgumentNullException>(() => facade.Hire(null!));
    }
}
