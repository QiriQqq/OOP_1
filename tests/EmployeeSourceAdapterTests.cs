using NSubstitute;
using Xunit;

public class EmployeeSourceAdapterTests
{
    [Fact]
    public void Adapter_converts_name_date_and_salary()
    {
        var stub = new StubExternalHrSystem(0,
            new ExternalHrRow("  Кузнецов   Кирилл  Андреевич ", "20210315", 5500050));
        IEmployeeSource source = new EmployeeSourceAdapter(stub);

        IReadOnlyList<EmployeeRecord> records = source.GetAll();

        Assert.Single(records);
        Assert.Equal("Кузнецов Кирилл Андреевич", records[0].FullName);
        Assert.Equal(new DateTime(2021, 3, 15), records[0].HireDate);
        Assert.Equal(55000.5, records[0].Salary);
        Assert.Equal(1, stub.ExportCount);
    }

    [Fact]
    public void Adapter_converts_every_row_of_export()
    {
        var stub = new StubExternalHrSystem(0,
            new ExternalHrRow("Иванов Иван Иванович", "20200101", 4000000),
            new ExternalHrRow("Петров Пётр Петрович", "20190630", 2500000));
        var adapter = new EmployeeSourceAdapter(stub);

        IReadOnlyList<EmployeeRecord> records = adapter.GetAll();

        Assert.Equal(2, records.Count);
        Assert.Equal(40000.0, records[0].Salary);
        Assert.Equal(new DateTime(2019, 6, 30), records[1].HireDate);
    }

    [Fact]
    public void Adapter_returns_empty_list_for_empty_export()
    {
        var adapter = new EmployeeSourceAdapter(new StubExternalHrSystem(0));

        Assert.Empty(adapter.GetAll());
    }

    [Theory]
    [InlineData(1, "недостаточно прав")]
    [InlineData(2, "недоступна")]
    [InlineData(3, "неверном формате")]
    [InlineData(77, "77")]
    public void Adapter_translates_error_codes_to_exceptions(int code, string expectedFragment)
    {
        var adapter = new EmployeeSourceAdapter(new StubExternalHrSystem(code));

        var exception = Assert.Throws<EmployeeSourceException>(() => adapter.GetAll());

        Assert.Contains(expectedFragment, exception.Message);
    }

    [Fact]
    public void Adapter_rejects_date_in_foreign_format()
    {
        var adapter = new EmployeeSourceAdapter(new StubExternalHrSystem(0,
            new ExternalHrRow("Иванов Иван Иванович", "15.03.2021", 4000000)));

        Assert.Throws<EmployeeSourceException>(() => adapter.GetAll());
    }

    [Fact]
    public void Adapter_works_with_nsubstitute_stub_of_foreign_system()
    {
        var system = Substitute.For<IExternalHrSystem>();
        system.Export().Returns(new ExternalHrExport(0, new[]
        {
            new ExternalHrRow("Орлов Олег Олегович", "20180101", 3000000)
        }));
        var adapter = new EmployeeSourceAdapter(system);

        IReadOnlyList<EmployeeRecord> records = adapter.GetAll();

        Assert.Equal("Орлов Олег Олегович", records[0].FullName);
        system.Received(1).Export();
    }

    [Fact]
    public void Adapter_does_not_apply_domain_rules_to_salary()
    {
        var adapter = new EmployeeSourceAdapter(new StubExternalHrSystem(0,
            new ExternalHrRow("Иванов Иван Иванович", "20200101", 100)));

        Assert.Equal(1.0, adapter.GetAll()[0].Salary);
    }

    [Fact]
    public void Null_foreign_system_is_rejected_by_constructor()
    {
        Assert.Throws<ArgumentNullException>(() => new EmployeeSourceAdapter(null!));
    }
}
