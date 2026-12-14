using ConwayApi.Domain;
using ConwayApi.Repositories;

namespace ConwayApi.Services.Tests;

public sealed class BoardStorageRepositoryTests
{
    [Fact]
    public async Task SaveAsync_reports_an_unavailable_storage_path()
    {
        var blockingFile = await CreateBlockingFileAsync();

        try
        {
            var repository = new JsonBoardRepository(blockingFile);

            await Assert.ThrowsAsync<BoardStorageUnavailableException>(() =>
                repository.SaveAsync(new Board([]), CancellationToken.None));
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }

    [Fact]
    public async Task FindByIdAsync_reports_an_unavailable_storage_path()
    {
        var blockingFile = await CreateBlockingFileAsync();

        try
        {
            var repository = new JsonBoardRepository(blockingFile);

            await Assert.ThrowsAsync<BoardStorageUnavailableException>(() =>
                repository.FindByIdAsync(Guid.NewGuid(), CancellationToken.None));
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }

    [Fact]
    public async Task FindByIdAsync_reports_corrupted_board_data()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"conway-api-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var id = Guid.NewGuid();
        var boardPath = Path.Combine(directory, $"{id:D}.json");
        await File.WriteAllTextAsync(boardPath, "{ invalid json");

        try
        {
            var repository = new JsonBoardRepository(directory);

            await Assert.ThrowsAsync<BoardStorageDataException>(() =>
                repository.FindByIdAsync(id, CancellationToken.None));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task DeleteAsync_removes_an_existing_board()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"conway-api-tests-{Guid.NewGuid():N}");

        try
        {
            var repository = new JsonBoardRepository(directory);
            var board = new Board([new Cell(1, 2)]);
            await repository.SaveAsync(board, CancellationToken.None);

            Assert.True(await repository.DeleteAsync(board.Id, CancellationToken.None));
            Assert.Null(await repository.FindByIdAsync(board.Id, CancellationToken.None));
            Assert.False(await repository.DeleteAsync(board.Id, CancellationToken.None));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task SaveAsync_persists_and_reads_each_generation()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"conway-api-tests-{Guid.NewGuid():N}");

        try
        {
            var repository = new JsonBoardRepository(directory);
            var initialBoard = new Board([new Cell(0, 0), new Cell(1, 0), new Cell(2, 0)]);
            var firstGeneration = initialBoard.NextGeneration();
            var secondGeneration = firstGeneration.NextGeneration();

            await repository.SaveAsync(initialBoard, CancellationToken.None);
            await repository.SaveAsync(firstGeneration, CancellationToken.None);
            await repository.SaveAsync(secondGeneration, CancellationToken.None);

            AssertBoardState(initialBoard, await repository.FindByIdAsync(initialBoard.Id, CancellationToken.None));
            AssertBoardState(
                firstGeneration,
                await repository.FindGenerationAsync(initialBoard.Id, 1, CancellationToken.None));
            AssertBoardState(
                secondGeneration,
                await repository.FindGenerationAsync(initialBoard.Id, 2, CancellationToken.None));
            AssertBoardState(
                secondGeneration,
                await repository.FindLatestGenerationAsync(initialBoard.Id, CancellationToken.None));
            Assert.True(File.Exists(Path.Combine(directory, $"{initialBoard.Id:D}.json")));
            Assert.True(File.Exists(Path.Combine(directory, initialBoard.Id.ToString("D"), "1.json")));
            Assert.True(File.Exists(Path.Combine(directory, initialBoard.Id.ToString("D"), "2.json")));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task DeleteAsync_removes_all_persisted_generations()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"conway-api-tests-{Guid.NewGuid():N}");

        try
        {
            var repository = new JsonBoardRepository(directory);
            var initialBoard = new Board([new Cell(0, 0), new Cell(1, 0), new Cell(2, 0)]);
            await repository.SaveAsync(initialBoard, CancellationToken.None);
            await repository.SaveAsync(initialBoard.NextGeneration(), CancellationToken.None);

            Assert.True(await repository.DeleteAsync(initialBoard.Id, CancellationToken.None));
            Assert.Null(await repository.FindByIdAsync(initialBoard.Id, CancellationToken.None));
            Assert.Null(await repository.FindGenerationAsync(initialBoard.Id, 1, CancellationToken.None));
            Assert.False(Directory.Exists(Path.Combine(directory, initialBoard.Id.ToString("D"))));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task DeleteAsync_returns_false_for_a_missing_board()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"conway-api-tests-{Guid.NewGuid():N}");
        var repository = new JsonBoardRepository(directory);

        Assert.False(await repository.DeleteAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAsync_reports_an_unavailable_storage_path()
    {
        var blockingFile = await CreateBlockingFileAsync();

        try
        {
            var repository = new JsonBoardRepository(blockingFile);

            await Assert.ThrowsAsync<BoardStorageUnavailableException>(() =>
                repository.DeleteAsync(Guid.NewGuid(), CancellationToken.None));
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }

    private static async Task<string> CreateBlockingFileAsync()
    {
        var path = Path.Combine(Path.GetTempPath(), $"conway-api-tests-{Guid.NewGuid():N}");
        await File.WriteAllTextAsync(path, "not a directory");
        return path;
    }

    private static void AssertBoardState(Board expected, Board? actual)
    {
        Assert.NotNull(actual);
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal(expected.Generation, actual.Generation);
        Assert.True(expected.LiveCells.ToHashSet().SetEquals(actual.LiveCells));
    }
}
