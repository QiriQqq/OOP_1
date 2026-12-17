using NSubstitute;
using Xunit;

public class LazyPersonalFileTests
{
    [Fact]
    public void Source_is_not_called_before_first_access()
    {
        var source = Substitute.For<IPersonalFileSource>();

        var file = new LazyPersonalFile(7, source);

        Assert.Equal(7, file.EmployeeId);
        source.DidNotReceive().LoadDocuments(Arg.Any<int>());
    }

    [Fact]
    public void First_access_loads_documents_from_source()
    {
        var source = Substitute.For<IPersonalFileSource>();
        source.LoadDocuments(7).Returns(new[] { "Паспорт", "Трудовой договор" });
        var file = new LazyPersonalFile(7, source);

        Assert.Equal(new[] { "Паспорт", "Трудовой договор" }, file.Documents);
        source.Received(1).LoadDocuments(7);
    }

    [Fact]
    public void Repeated_access_does_not_load_again()
    {
        var source = new InMemoryPersonalFileSource();
        source.Add(7, new[] { "Паспорт" });
        IPersonalFile file = new LazyPersonalFile(7, source);

        _ = file.Documents;
        _ = file.Documents;
        _ = file.Documents;

        Assert.Equal(1, source.LoadCount);
    }

    [Fact]
    public void Missing_personal_file_is_reported_on_access_not_on_construction()
    {
        var source = new InMemoryPersonalFileSource();
        var file = new LazyPersonalFile(99, source);

        Assert.Equal(0, source.LoadCount);
        Assert.Throws<KeyNotFoundException>(() => file.Documents);
    }

    [Fact]
    public void Null_source_is_rejected_by_constructor()
    {
        Assert.Throws<ArgumentNullException>(() => new LazyPersonalFile(1, null!));
    }
}
