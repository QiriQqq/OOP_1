public interface IPersonalFile
{
    int EmployeeId { get; }
    IReadOnlyList<string> Documents { get; }
}

public interface IPersonalFileSource
{
    IReadOnlyList<string> LoadDocuments(int employeeId);
}

public interface IPositionDirectory
{
    IReadOnlyList<Position> GetAll();
}

public sealed class PersonalFile : IPersonalFile
{
    public int EmployeeId { get; }
    public IReadOnlyList<string> Documents { get; }

    public PersonalFile(int employeeId, IEnumerable<string> documents)
    {
        if (documents == null)
            throw new ArgumentNullException(nameof(documents));
        EmployeeId = employeeId;
        Documents = Array.AsReadOnly(documents.ToArray());
    }
}

public sealed class InMemoryPersonalFileSource : IPersonalFileSource
{
    private readonly Dictionary<int, string[]> _files = new();

    public int LoadCount { get; private set; }

    public void Add(int employeeId, IEnumerable<string> documents)
    {
        if (documents == null)
            throw new ArgumentNullException(nameof(documents));
        _files[employeeId] = documents.ToArray();
    }

    public IReadOnlyList<string> LoadDocuments(int employeeId)
    {
        LoadCount++;
        if (!_files.TryGetValue(employeeId, out string[]? documents))
            throw new KeyNotFoundException($"Личное дело сотрудника {employeeId} не найдено");
        return documents.ToArray();
    }
}

public sealed class LazyPersonalFile : IPersonalFile
{
    private readonly IPersonalFileSource _source;
    private IPersonalFile? _file;

    public int EmployeeId { get; }

    public LazyPersonalFile(int employeeId, IPersonalFileSource source)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        EmployeeId = employeeId;
    }

    public IReadOnlyList<string> Documents => Load().Documents;

    private IPersonalFile Load()
    {
        _file ??= new PersonalFile(EmployeeId, _source.LoadDocuments(EmployeeId));
        return _file;
    }
}

public sealed class InMemoryPositionDirectory : IPositionDirectory
{
    private readonly Position[] _positions;

    public int LoadCount { get; private set; }

    public InMemoryPositionDirectory(IEnumerable<Position> positions)
    {
        if (positions == null)
            throw new ArgumentNullException(nameof(positions));
        _positions = positions.ToArray();
    }

    public IReadOnlyList<Position> GetAll()
    {
        LoadCount++;
        return _positions.ToArray();
    }
}

public sealed class CachingPositionDirectory : IPositionDirectory
{
    private readonly IPositionDirectory _inner;
    private readonly ITimeProvider _timeProvider;
    private readonly TimeSpan _lifetime;
    private IReadOnlyList<Position>? _cached;
    private DateTime _loadedAt;

    public CachingPositionDirectory(IPositionDirectory inner, ITimeProvider timeProvider, TimeSpan lifetime)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        if (lifetime <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(lifetime), "Срок годности кеша должен быть больше нуля");
        _lifetime = lifetime;
    }

    public IReadOnlyList<Position> GetAll()
    {
        DateTime now = _timeProvider.Now;
        if (_cached == null || now - _loadedAt >= _lifetime)
        {
            _cached = Array.AsReadOnly(_inner.GetAll().ToArray());
            _loadedAt = now;
        }
        return _cached;
    }

    public void Invalidate()
    {
        _cached = null;
    }
}
