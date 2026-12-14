namespace ConwayApi.Repositories;

public class BoardStorageException(string message, Exception innerException)
    : Exception(message, innerException)
{
}

public sealed class BoardStorageUnavailableException(string message, Exception innerException)
    : BoardStorageException(message, innerException)
{
}

public sealed class BoardStorageDataException(string message, Exception innerException)
    : BoardStorageException(message, innerException)
{
}
