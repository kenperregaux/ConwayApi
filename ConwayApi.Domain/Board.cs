namespace ConwayApi.Domain;

public sealed class Board
{
    private readonly HashSet<Cell> _liveCells;

    public Board(IEnumerable<Cell> liveCells)
        : this(Guid.NewGuid(), liveCells, generation: 0)
    {
    }

    private Board(Guid id, IEnumerable<Cell> liveCells, long generation)
    {
        ArgumentNullException.ThrowIfNull(liveCells);

        if (id == Guid.Empty)
        {
            throw new ArgumentException("Board ID cannot be empty.", nameof(id));
        }

        if (generation < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(generation));
        }

        Id = id;
        _liveCells = new HashSet<Cell>(liveCells);
        Generation = generation;
    }

    /// <summary>
    /// Restores a board from its unique identifier, live cells, and generation number. 
    /// </summary>
    /// <param name="id">The unique identifier of the board.</param>
    /// <param name="liveCells">The collection of live cells.</param>
    /// <param name="generation">The generation number.</param>
    /// <returns>The restored board.</returns>
    public static Board Restore(Guid id, IEnumerable<Cell> liveCells, long generation) =>
        new(id, liveCells, generation);

    public Guid Id { get; }

    public long Generation { get; }

    public IReadOnlyCollection<Cell> LiveCells => [.. _liveCells];

    public bool IsAliveAt(Cell cell) => _liveCells.Contains(cell);

    /// <summary>
    /// Calculates the next generation of the board based on the current state of live cells.
    /// </summary>
    /// <returns>The next generation of the board.</returns>
    public Board NextGeneration()
    {
        var neighborCounts = new Dictionary<Cell, int>();

        foreach (var liveCell in _liveCells)
        {
            neighborCounts.TryAdd(liveCell, 0);

            foreach (var neighbor in liveCell.GetNeighbors())
            {
                neighborCounts[neighbor] = neighborCounts.GetValueOrDefault(neighbor) + 1;
            }
        }

        var nextLiveCells = neighborCounts
            .Where(entry =>
                entry.Value == 3 ||
                (entry.Value == 2 && _liveCells.Contains(entry.Key)))
            .Select(entry => entry.Key);

        return new Board(Id, nextLiveCells, checked(Generation + 1));
    }
}
