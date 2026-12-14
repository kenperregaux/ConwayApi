using ConwayApi.Domain;
using ConwayApi.Repositories;
using ConwayApi.Services;

namespace ConwayApi.Services.Tests;

public sealed class BoardServiceTests
{
    [Fact]
    public async Task CreateAsync_persists_the_new_board()
    {
        var repository = new InMemoryBoardRepository();
        var service = new BoardService(repository);
        var cells = new[] { new Cell(1, 2), new Cell(3, 4) };

        var board = await service.CreateAsync(cells, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, board.Id);
        Assert.Same(board, repository.Boards[board.Id][0]);
        Assert.True(repository.Boards[board.Id][0].LiveCells.ToHashSet().SetEquals(cells));
    }

    [Fact]
    public async Task GetNextGenerationAsync_returns_and_persists_the_next_state()
    {
        var initialCells = new[] { new Cell(0, 0), new Cell(1, 0), new Cell(2, 0) };
        var initialBoard = new Board(initialCells);
        var repository = new InMemoryBoardRepository(initialBoard);
        var service = new BoardService(repository);

        var nextBoard = await service.GetNextGenerationAsync(initialBoard.Id, CancellationToken.None);

        Assert.NotNull(nextBoard);
        Assert.Equal(1, nextBoard.Generation);
        Assert.True(nextBoard.LiveCells.ToHashSet().SetEquals(
            new[] { new Cell(1, -1), new Cell(1, 0), new Cell(1, 1) }));
        Assert.Equal(0, repository.Boards[initialBoard.Id][0].Generation);
        Assert.True(repository.Boards[initialBoard.Id][0].LiveCells.ToHashSet().SetEquals(initialCells));
        Assert.True(repository.Boards[initialBoard.Id].ContainsKey(1));
    }

    [Fact]
    public async Task GetNextGenerationAsync_advances_from_the_latest_persisted_generation()
    {
        var initialCells = new[] { new Cell(0, 0), new Cell(1, 0), new Cell(2, 0) };
        var initialBoard = new Board(initialCells);
        var repository = new InMemoryBoardRepository(initialBoard);
        var service = new BoardService(repository);

        var firstGeneration = await service.GetNextGenerationAsync(initialBoard.Id, CancellationToken.None);
        var secondGeneration = await service.GetNextGenerationAsync(initialBoard.Id, CancellationToken.None);

        Assert.NotNull(firstGeneration);
        Assert.NotNull(secondGeneration);
        Assert.Equal(1, firstGeneration.Generation);
        Assert.Equal(2, secondGeneration.Generation);
        Assert.True(secondGeneration.LiveCells.ToHashSet().SetEquals(initialCells));
        Assert.Equal(new long[] { 0, 1, 2 }, repository.Boards[initialBoard.Id].Keys);
    }

    [Fact]
    public async Task GetGenerationsAheadAsync_returns_the_requested_generation()
    {
        var initialCells = new[] { new Cell(0, 0), new Cell(1, 0), new Cell(2, 0) };
        var initialBoard = new Board(initialCells);
        var repository = new InMemoryBoardRepository(initialBoard);
        var service = new BoardService(repository);

        var result = await service.GetGenerationsAheadAsync(
            initialBoard.Id,
            generations: 4,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(4, result.Generation);
        Assert.True(result.LiveCells.ToHashSet().SetEquals(initialCells));
        Assert.Equal(new long[] { 0, 1, 2, 3, 4 }, repository.Boards[initialBoard.Id].Keys);
    }

    [Fact]
    public async Task GetGenerationsAheadAsync_advances_from_the_latest_persisted_generation()
    {
        var initialBoard = new Board([new Cell(0, 0), new Cell(1, 0), new Cell(2, 0)]);
        var repository = new InMemoryBoardRepository(initialBoard);
        var persistedGeneration = initialBoard.NextGeneration();
        await repository.SaveAsync(persistedGeneration, CancellationToken.None);
        var service = new BoardService(repository);

        var result = await service.GetGenerationsAheadAsync(
            initialBoard.Id,
            generations: 4,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(5, result.Generation);
        Assert.True(result.LiveCells.ToHashSet().SetEquals(persistedGeneration.LiveCells));
        Assert.Equal(new long[] { 0, 1, 2, 3, 4, 5 }, repository.Boards[initialBoard.Id].Keys);
    }

    [Fact]
    public async Task GetGenerationsAheadAsync_with_zero_returns_the_latest_persisted_generation()
    {
        var initialBoard = new Board([new Cell(0, 0), new Cell(1, 0), new Cell(2, 0)]);
        var repository = new InMemoryBoardRepository(initialBoard);
        var persistedGeneration = initialBoard.NextGeneration();
        await repository.SaveAsync(persistedGeneration, CancellationToken.None);
        var service = new BoardService(repository);

        var result = await service.GetGenerationsAheadAsync(
            initialBoard.Id,
            generations: 0,
            CancellationToken.None);

        Assert.Same(persistedGeneration, result);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(BoardService.MaximumGenerationCount + 1)]
    public async Task GetGenerationsAheadAsync_rejects_out_of_range_generation_counts(int generations)
    {
        var service = new BoardService(new InMemoryBoardRepository(new Board([])));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.GetGenerationsAheadAsync(Guid.NewGuid(), generations, CancellationToken.None));
    }

    [Fact]
    public async Task GetFinalStateAsync_returns_a_still_life()
    {
        var initialCells = new[]
        {
            new Cell(0, 0),
            new Cell(1, 0),
            new Cell(0, 1),
            new Cell(1, 1)
        };
        var initialBoard = new Board(initialCells);
        var repository = new InMemoryBoardRepository(initialBoard);
        var service = new BoardService(repository);

        var result = await service.GetFinalStateAsync(initialBoard.Id, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.IsStable);
        Assert.False(result.ReachedIterationLimit);
        Assert.Equal(1, result.Board.Generation);
        Assert.True(repository.Boards[initialBoard.Id].ContainsKey(1));
        Assert.Null(result.CycleStartGeneration);
        Assert.Null(result.CycleLength);
    }

    [Fact]
    public async Task GetFinalStateAsync_detects_a_period_two_cycle()
    {
        var initialBoard = new Board(new[]
        {
            new Cell(0, 0),
            new Cell(1, 0),
            new Cell(2, 0)
        });
        var repository = new InMemoryBoardRepository(initialBoard);
        var service = new BoardService(repository);

        var result = await service.GetFinalStateAsync(initialBoard.Id, CancellationToken.None);

        Assert.NotNull(result);
        Assert.False(result.IsStable);
        Assert.False(result.ReachedIterationLimit);
        Assert.Equal(2, result.Board.Generation);
        Assert.Equal(0, result.CycleStartGeneration);
        Assert.Equal(2, result.CycleLength);
        Assert.Equal(new long[] { 0, 1, 2 }, repository.Boards[initialBoard.Id].Keys);
    }

    [Fact]
    public async Task GetFinalStateAsync_starts_from_the_latest_persisted_generation()
    {
        var initialBoard = new Board(new[]
        {
            new Cell(0, 0),
            new Cell(1, 0),
            new Cell(2, 0)
        });
        var repository = new InMemoryBoardRepository(initialBoard);
        var latestBoard = initialBoard.NextGeneration();
        await repository.SaveAsync(latestBoard, CancellationToken.None);
        var service = new BoardService(repository);

        var result = await service.GetFinalStateAsync(initialBoard.Id, CancellationToken.None);

        Assert.NotNull(result);
        Assert.False(result.IsStable);
        Assert.False(result.ReachedIterationLimit);
        Assert.Equal(3, result.Board.Generation);
        Assert.Equal(1, result.CycleStartGeneration);
        Assert.Equal(2, result.CycleLength);
        Assert.Equal(new long[] { 0, 1, 2, 3 }, repository.Boards[initialBoard.Id].Keys);
    }

    [Fact]
    public async Task GetFinalStateAsync_stops_after_5000_generations_for_a_glider()
    {
        var initialBoard = new Board(new[]
        {
            new Cell(1, 0),
            new Cell(2, 1),
            new Cell(0, 2),
            new Cell(1, 2),
            new Cell(2, 2)
        });
        var service = new BoardService(new InMemoryBoardRepository(initialBoard));

        var result = await service.GetFinalStateAsync(initialBoard.Id, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.ReachedIterationLimit);
        Assert.Equal(5_000, result.Board.Generation);
    }

    [Fact]
    public async Task GetOperations_return_null_for_unknown_board_ids()
    {
        var service = new BoardService(new InMemoryBoardRepository());
        var id = Guid.NewGuid();

        Assert.Null(await service.GetAsync(id, CancellationToken.None));
        Assert.False(await service.DeleteAsync(id, CancellationToken.None));
        Assert.Null(await service.GetNextGenerationAsync(id, CancellationToken.None));
        Assert.Null(await service.GetGenerationsAheadAsync(id, 1, CancellationToken.None));
        Assert.Null(await service.GetFinalStateAsync(id, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAsync_removes_an_existing_board()
    {
        var board = new Board([new Cell(1, 2)]);
        var repository = new InMemoryBoardRepository(board);
        await repository.SaveAsync(board.NextGeneration(), CancellationToken.None);
        var service = new BoardService(repository);

        var deleted = await service.DeleteAsync(board.Id, CancellationToken.None);

        Assert.True(deleted);
        Assert.False(repository.Boards.ContainsKey(board.Id));
        Assert.False(await service.DeleteAsync(board.Id, CancellationToken.None));
    }

    private sealed class InMemoryBoardRepository : IBoardRepository
    {
        private readonly Dictionary<Guid, SortedDictionary<long, Board>> _boards = new();

        public InMemoryBoardRepository()
        {
        }

        public InMemoryBoardRepository(Board initialBoard)
        {
            _boards.Add(initialBoard.Id, new SortedDictionary<long, Board>
            {
                [initialBoard.Generation] = initialBoard
            });
        }

        public IReadOnlyDictionary<Guid, SortedDictionary<long, Board>> Boards => _boards;

        public Task SaveAsync(Board board, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!_boards.TryGetValue(board.Id, out var generations))
            {
                generations = new SortedDictionary<long, Board>();
                _boards.Add(board.Id, generations);
            }

            generations[board.Generation] = board;
            return Task.CompletedTask;
        }

        public Task<Board?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var board = _boards.TryGetValue(id, out var generations) &&
                generations.TryGetValue(0, out var initialBoard)
                    ? initialBoard
                    : null;
            return Task.FromResult(board);
        }

        public Task<Board?> FindGenerationAsync(
            Guid id,
            long generation,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var board = _boards.TryGetValue(id, out var generations) &&
                generations.TryGetValue(generation, out var storedGeneration)
                    ? storedGeneration
                    : null;
            return Task.FromResult(board);
        }

        public Task<Board?> FindLatestGenerationAsync(Guid id, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var board = _boards.TryGetValue(id, out var generations)
                ? generations.Values.LastOrDefault()
                : null;
            return Task.FromResult(board);
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_boards.Remove(id));
        }
    }
}
