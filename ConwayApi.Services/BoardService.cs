using ConwayApi.Domain;
using ConwayApi.Repositories;

namespace ConwayApi.Services;

public sealed class BoardService(IBoardRepository boardRepository) : IBoardService
{
    public const int MaximumGenerationCount = 10_000;
    public const int MaximumFinalStateIterations = 5_000;

    private static readonly BoardStateComparer StateComparer = new();

    /// <inheritdoc/>
    public async Task<Board> CreateAsync(
        IEnumerable<Cell> liveCells,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(liveCells);

        var board = new Board(liveCells);
        await boardRepository.SaveAsync(board, cancellationToken);
        return board;
    }

    /// <inheritdoc/>
    public Task<Board?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        boardRepository.FindByIdAsync(id, cancellationToken);

    /// <inheritdoc/>
    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken) =>
        boardRepository.DeleteAsync(id, cancellationToken);
    
    /// <inheritdoc/>
    public async Task<Board?> GetNextGenerationAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var latestBoard = await boardRepository.FindLatestGenerationAsync(id, cancellationToken);
        if (latestBoard is null)
        {
            return null;
        }

        var nextBoard = latestBoard.NextGeneration();
        await boardRepository.SaveAsync(nextBoard, cancellationToken);
        return nextBoard;
    }

    /// <inheritdoc/>
    public async Task<Board?> GetGenerationsAheadAsync(
        Guid id,
        int generations,
        CancellationToken cancellationToken)
    {
        if (generations is < 0 or > MaximumGenerationCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(generations),
                $"Generation count must be between 0 and {MaximumGenerationCount}.");
        }

        var board = await boardRepository.FindLatestGenerationAsync(id, cancellationToken);
        if (board is null)
        {
            return null;
        }

        for (var generation = 0; generation < generations; generation++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            board = board.NextGeneration();
            await boardRepository.SaveAsync(board, cancellationToken);
        }

        return board;
    }

    /// <inheritdoc/>
    public async Task<FinalBoardState?> GetFinalStateAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var currentBoard = await boardRepository.FindLatestGenerationAsync(id, cancellationToken);
        if (currentBoard is null)
        {
            return null;
        }

        var generationsByState = new Dictionary<Board, long>(StateComparer)
        {
            [currentBoard] = currentBoard.Generation
        };

        for (var generation = 0; generation < MaximumFinalStateIterations; generation++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var nextGeneration = currentBoard.Generation + 1;
            var nextBoard = await boardRepository.FindGenerationAsync(
                id,
                nextGeneration,
                cancellationToken);

            if (nextBoard is null)
            {
                nextBoard = currentBoard.NextGeneration();
                await boardRepository.SaveAsync(nextBoard, cancellationToken);
            }

            if (StateComparer.Equals(currentBoard, nextBoard))
            {
                return new FinalBoardState(
                    nextBoard,
                    IsStable: true,
                    CycleStartGeneration: null,
                    CycleLength: null,
                    ReachedIterationLimit: false);
            }

            if (generationsByState.TryGetValue(nextBoard, out var cycleStartGeneration))
            {
                return new FinalBoardState(
                    nextBoard,
                    IsStable: false,
                    CycleStartGeneration: cycleStartGeneration,
                    CycleLength: nextBoard.Generation - cycleStartGeneration,
                    ReachedIterationLimit: false);
            }

            generationsByState.Add(nextBoard, nextBoard.Generation);
            currentBoard = nextBoard;
        }

        return new FinalBoardState(
            currentBoard,
            IsStable: false,
            CycleStartGeneration: null,
            CycleLength: null,
            ReachedIterationLimit: true);
    }

    private sealed class BoardStateComparer : IEqualityComparer<Board>
    {
        public bool Equals(Board? first, Board? second)
        {
            if (ReferenceEquals(first, second))
            {
                return true;
            }

            if (first is null || second is null)
            {
                return false;
            }

            return first.LiveCells.ToHashSet().SetEquals(second.LiveCells);
        }

        public int GetHashCode(Board board)
        {
            var hashCode = 0;
            foreach (var cell in board.LiveCells)
            {
                hashCode ^= HashCode.Combine(cell.X, cell.Y);
            }

            return hashCode;
        }
    }
}
