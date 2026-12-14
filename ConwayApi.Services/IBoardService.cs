using ConwayApi.Domain;

namespace ConwayApi.Services;

/// <summary>
/// Service interface for managing Conway's game of life boards.
/// </summary>
public interface IBoardService
{
    /// <summary>
    /// Creates a new board with the specified live cells and stores it in the repository.
    /// </summary>
    /// <param name="liveCells">The collection of live cells in the board.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The created board.</returns>
    Task<Board> CreateAsync(IEnumerable<Cell> liveCells, CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves a board by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the board.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The retrieved board or null if not found.</returns>
    Task<Board?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a board by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the board.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A value indicating whether the board was deleted.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Creates, stores and retrieves the next generation of a board by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the board.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The retrieved board or null if not found.</returns>
    Task<Board?> GetNextGenerationAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Creates, stores and retrieves a board that is a specified number of generations ahead of the current state.
    /// </summary>
    /// <param name="id">The unique identifier of the board.</param>
    /// <param name="generations">The number of generations to advance.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The retrieved board or null if not found.</returns>
    Task<Board?> GetGenerationsAheadAsync(
        Guid id,
        int generations,
        CancellationToken cancellationToken);

    /// <summary>
    /// Creates, stores and retrieves the final state of a board, including information about stability and cycles.
    /// </summary>
    /// <param name="id">The unique identifier of the board.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The final state of the board or null if not found.</returns>
    Task<FinalBoardState?> GetFinalStateAsync(Guid id, CancellationToken cancellationToken);
}

public sealed record FinalBoardState(
    Board Board,
    bool IsStable,
    long? CycleStartGeneration,
    long? CycleLength,
    bool ReachedIterationLimit);
