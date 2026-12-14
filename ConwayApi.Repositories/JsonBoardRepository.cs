using System.Globalization;
using System.Text.Json;
using ConwayApi.Domain;

namespace ConwayApi.Repositories;

public sealed class JsonBoardRepository : IBoardRepository
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly string _directoryPath;

    public JsonBoardRepository(string directoryPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);
        _directoryPath = Path.GetFullPath(directoryPath);
    }

    /// <inheritdoc/>
    public async Task SaveAsync(Board board, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(board);

        var targetPath = GetGenerationPath(board.Id, board.Generation);
        var targetDirectory = Path.GetDirectoryName(targetPath)!;
        var temporaryPath = Path.Combine(
            targetDirectory,
            $".{board.Id:N}.{Guid.NewGuid():N}.tmp");

        try
        {
            Directory.CreateDirectory(targetDirectory);

            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                var storedBoard = new StoredBoard(board.Id, board.Generation, board.LiveCells.ToArray());
                await JsonSerializer.SerializeAsync(stream, storedBoard, SerializerOptions, cancellationToken);
                await stream.FlushAsync(cancellationToken);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, targetPath, overwrite: board.Generation > 0);
        }
        catch (IOException exception)
        {
            throw CreateStorageUnavailableException(exception, temporaryPath);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw CreateStorageUnavailableException(exception, temporaryPath);
        }
        catch (JsonException exception)
        {
            var cleanupException = TryDeleteTemporaryFile(temporaryPath);
            Exception innerException = cleanupException is null
                ? exception
                : new AggregateException(exception, cleanupException);
            throw new BoardStorageException("Board data could not be serialized.", innerException);
        }
        catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested)
        {
            var cleanupException = TryDeleteTemporaryFile(temporaryPath);
            if (cleanupException is not null)
            {
                throw new BoardStorageUnavailableException(
                    "Board storage could not clean up a cancelled write.",
                    new AggregateException(exception, cleanupException));
            }

            throw;
        }
    }

    /// <inheritdoc/>
    public Task<Board?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        FindGenerationAsync(id, generation: 0, cancellationToken: cancellationToken);

    /// <inheritdoc/>
    public Task<Board?> FindGenerationAsync(
        Guid id,
        long generation,
        CancellationToken cancellationToken)
    {
        if (generation < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(generation));
        }

        var path = GetGenerationPath(id, generation);
        var storageDirectory = generation == 0 ? _directoryPath : GetGenerationDirectory(id);
        return ReadBoardAsync(path, id, generation, storageDirectory, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<Board?> FindLatestGenerationAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var latestGeneration = FindLatestGenerationNumber(id);
        if (latestGeneration == 0)
        {
            return await FindByIdAsync(id, cancellationToken);
        }

        var latestBoard = await FindGenerationAsync(id, latestGeneration, cancellationToken);
        return latestBoard ?? await FindByIdAsync(id, cancellationToken);
    }

    /// <summary>
    /// Reads a board from the specified file path, validating its unique identifier and generation number.
    /// </summary>
    /// <param name="path">The path to the file containing the board data.</param>
    /// <param name="id">The unique identifier of the board.</param>
    /// <param name="generation">The generation number of the board.</param>
    /// <param name="storageDirectory">The directory where the board data is stored.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="BoardStorageDataException"></exception>
    /// <exception cref="BoardStorageUnavailableException"></exception>
    private async Task<Board?> ReadBoardAsync(
        string path,
        Guid id,
        long generation,
        string storageDirectory,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 4096,
                FileOptions.Asynchronous | FileOptions.SequentialScan);

            var storedBoard = await JsonSerializer.DeserializeAsync<StoredBoard>(
                stream,
                SerializerOptions,
                cancellationToken);

            if (storedBoard is null ||
                storedBoard.Id != id ||
                storedBoard.Generation != generation ||
                storedBoard.LiveCells is null)
            {
                throw new BoardStorageDataException(
                    "Stored board data is invalid.",
                    new InvalidDataException($"Stored board {id} generation {generation} is invalid."));
            }

            try
            {
                return Board.Restore(storedBoard.Id, storedBoard.LiveCells, storedBoard.Generation);
            }
            catch (ArgumentException exception)
            {
                throw new BoardStorageDataException("Stored board data is invalid.", exception);
            }
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException exception)
        {
            if (File.Exists(storageDirectory))
            {
                throw new BoardStorageUnavailableException(
                    "The board storage directory is not available.",
                    exception);
            }

            return null;
        }
        catch (JsonException exception)
        {
            throw new BoardStorageDataException("Stored board data is invalid.", exception);
        }
        catch (IOException exception)
        {
            throw new BoardStorageUnavailableException("Board storage could not be read.", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new BoardStorageUnavailableException("Board storage could not be read.", exception);
        }
    }

    /// <inheritdoc/>
    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var deletedInitialState = DeleteFileIfPresent(GetGenerationPath(id, 0), _directoryPath);
        var deletedGenerations = DeleteDirectoryIfPresent(GetGenerationDirectory(id), _directoryPath);

        return Task.FromResult(deletedInitialState || deletedGenerations);
    }

    private string GetGenerationDirectory(Guid id) => Path.Combine(_directoryPath, id.ToString("D"));

    private string GetGenerationPath(Guid id, long generation) =>
        generation == 0
            ? Path.Combine(_directoryPath, $"{id:D}.json")
            : Path.Combine(
                GetGenerationDirectory(id),
                $"{generation.ToString(CultureInfo.InvariantCulture)}.json");

    /// <summary>
    /// Finds the latest generation number of a board by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the board.</param>
    /// <returns>The latest generation number.</returns>
    /// <exception cref="BoardStorageUnavailableException"></exception>
    private long FindLatestGenerationNumber(Guid id)
    {
        var generationDirectory = GetGenerationDirectory(id);
        var latestGeneration = 0L;

        try
        {
            foreach (var path in Directory.EnumerateFiles(generationDirectory, "*.json"))
            {
                var fileName = Path.GetFileNameWithoutExtension(path);
                if (long.TryParse(
                        fileName,
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out var generation) &&
                    generation > latestGeneration)
                {
                    latestGeneration = generation;
                }
            }
        }
        catch (DirectoryNotFoundException exception)
        {
            if (File.Exists(_directoryPath) || File.Exists(generationDirectory))
            {
                throw new BoardStorageUnavailableException(
                    "The board generation storage directory is not available.",
                    exception);
            }
        }
        catch (IOException exception)
        {
            throw new BoardStorageUnavailableException(
                "Board generations could not be enumerated.",
                exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new BoardStorageUnavailableException(
                "Board generations could not be enumerated.",
                exception);
        }

        return latestGeneration;
    }

    private static bool DeleteFileIfPresent(string path, string storageDirectory)
    {
        try
        {
            File.GetAttributes(path);
            File.Delete(path);
            return true;
        }
        catch (FileNotFoundException)
        {
            return false;
        }
        catch (DirectoryNotFoundException exception)
        {
            if (File.Exists(storageDirectory))
            {
                throw new BoardStorageUnavailableException(
                    "The board storage directory is not available.",
                    exception);
            }

            return false;
        }
        catch (IOException exception)
        {
            throw new BoardStorageUnavailableException("Board storage could not be updated.", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new BoardStorageUnavailableException("Board storage could not be updated.", exception);
        }
    }

    private static bool DeleteDirectoryIfPresent(string path, string storageDirectory)
    {
        try
        {
            var attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.Directory) == 0)
            {
                throw new BoardStorageUnavailableException(
                    "The generation storage path is not a directory.",
                    new InvalidDataException());
            }

            Directory.Delete(path, recursive: true);
            return true;
        }
        catch (FileNotFoundException)
        {
            return false;
        }
        catch (DirectoryNotFoundException exception)
        {
            if (File.Exists(storageDirectory))
            {
                throw new BoardStorageUnavailableException(
                    "The board storage directory is not available.",
                    exception);
            }

            return false;
        }
        catch (IOException exception)
        {
            throw new BoardStorageUnavailableException("Board storage could not be updated.", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new BoardStorageUnavailableException("Board storage could not be updated.", exception);
        }
    }

    private static BoardStorageUnavailableException CreateStorageUnavailableException(
        Exception exception,
        string temporaryPath)
    {
        var cleanupException = TryDeleteTemporaryFile(temporaryPath);
        if (cleanupException is not null)
        {
            exception = new AggregateException(exception, cleanupException);
        }

        return new BoardStorageUnavailableException("Board storage could not be written.", exception);
    }

    private static Exception? TryDeleteTemporaryFile(string temporaryPath)
    {
        try
        {
            File.Delete(temporaryPath);
            return null;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            return exception;
        }
    }

    private sealed record StoredBoard(Guid Id, long Generation, Cell[] LiveCells);
}
