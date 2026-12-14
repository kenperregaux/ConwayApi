using System.ComponentModel.DataAnnotations;

namespace ConwayApi.Api.Contracts;

/// <summary>Request body containing the live cells for a new board.</summary>
public sealed record CreateBoardRequest
{
    [Required]
    public required IReadOnlyCollection<CellInput> LiveCells { get; init; }
}

/// <summary>Coordinates of a cell included in a board request.</summary>
public sealed record CellInput(long X, long Y);

/// <summary>Identifier returned after a board is stored.</summary>
public sealed record CreateBoardResponse(Guid Id);

/// <summary>A board state and its generation.</summary>
public sealed record BoardResponse(
    Guid Id,
    long Generation,
    IReadOnlyCollection<CellResponse> LiveCells);

/// <summary>Coordinates of a live cell in a board response.</summary>
public sealed record CellResponse(long X, long Y);

/// <summary>The result of searching for a final board state.</summary>
public sealed record FinalBoardResponse(
    Guid Id,
    long Generation,
    IReadOnlyCollection<CellResponse> LiveCells,
    BoardConclusion Conclusion,
    long? CycleStartGeneration,
    long? CycleLength);

/// <summary>Describes how final-state detection concluded.</summary>
public enum BoardConclusion
{
    Stable,
    Cycle
}
