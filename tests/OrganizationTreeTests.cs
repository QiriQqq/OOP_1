using Xunit;

public class OrganizationTreeTests
{
    [Fact]
    public void Payroll_fund_sums_subtree_four_levels_deep()
    {
        var company = new Division("Компания");
        var engineering = new Division("Разработка");
        var backend = new Division("Бэкенд");
        backend.Add(new EmployeeNode(TestData.Salaried(20000)));
        backend.Add(new EmployeeNode(TestData.Salaried(30000)));
        engineering.Add(backend);
        engineering.Add(new EmployeeNode(TestData.Salaried(40000)));
        company.Add(engineering);
        company.Add(new EmployeeNode(TestData.Salaried(50000)));

        Assert.Equal(50000, backend.PayrollFund());
        Assert.Equal(90000, engineering.PayrollFund());
        Assert.Equal(140000, company.PayrollFund());
    }

    [Fact]
    public void Leaf_fund_is_payment_of_employee()
    {
        IOrgNode node = new EmployeeNode(TestData.Salaried(60000, new PercentBonus(5)));

        Assert.Equal(63000, node.PayrollFund());
    }

    [Fact]
    public void Empty_division_has_zero_fund()
    {
        Assert.Equal(0, new Division("Пустое").PayrollFund());
    }

    [Fact]
    public void Adding_division_to_itself_is_rejected()
    {
        var division = new Division("Отдел");

        Assert.Throws<ArgumentException>(() => division.Add(division));
        Assert.Empty(division.Children);
    }

    [Fact]
    public void Adding_ancestor_as_descendant_is_rejected()
    {
        var root = new Division("Корень");
        var middle = new Division("Середина");
        var leafDivision = new Division("Лист");
        root.Add(middle);
        middle.Add(leafDivision);

        Assert.Throws<ArgumentException>(() => leafDivision.Add(root));
        Assert.Empty(leafDivision.Children);
    }

    [Fact]
    public void Adding_same_node_twice_is_rejected()
    {
        var division = new Division("Отдел");
        var node = new EmployeeNode(TestData.Salaried());
        division.Add(node);

        Assert.Throws<ArgumentException>(() => division.Add(node));
        Assert.Single(division.Children);
    }

    [Fact]
    public void Adding_null_is_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => new Division("Отдел").Add(null!));
    }

    [Fact]
    public void Removed_node_is_no_longer_counted()
    {
        var division = new Division("Отдел");
        var node = new EmployeeNode(TestData.Salaried(30000));
        division.Add(node);
        division.Add(new EmployeeNode(TestData.Salaried(20000)));

        Assert.True(division.Remove(node));
        Assert.False(division.Remove(node));
        Assert.Equal(20000, division.PayrollFund());
    }

    [Fact]
    public void New_kind_of_leaf_is_added_by_one_class()
    {
        var division = new Division("Отдел");
        division.Add(new EmployeeNode(TestData.Salaried(20000)));
        division.Add(new FixedFundNode("Вакансия", 15000));

        Assert.Equal(35000, division.PayrollFund());
    }

    [Fact]
    public void Division_rejects_empty_name()
    {
        Assert.Throws<ArgumentException>(() => new Division(" "));
    }

    [Fact]
    public void Employee_node_rejects_null_employee()
    {
        Assert.Throws<ArgumentNullException>(() => new EmployeeNode(null!));
    }
}
