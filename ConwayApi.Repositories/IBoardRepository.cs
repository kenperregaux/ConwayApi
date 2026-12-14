using ConwayApi.Domain;

namespace ConwayApi.Repositories;

public interface IBoardRepository
{
    /// <summary>
    /// Saves a board to the repository.
    /// </summary>
    /// <param name="board">The board to save.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task SaveAsync(Board board, CancellationToken cancellationToken);

    /// <summary>
    /// Finds a board by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the board.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task<Board?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Finds a specific generation of a board by its unique identifier and generation number.
    /// </summary>
    /// <param name="id">The unique identifier of the board.</param>
    /// <param name="generation">The generation number.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task<Board?> FindGenerationAsync(
        Guid id,
        long generation,
        CancellationToken cancellationToken);

    /// <summary>
    /// Finds the latest generation of a board by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the board.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task<Board?> FindLatestGenerationAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a board by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the board.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
