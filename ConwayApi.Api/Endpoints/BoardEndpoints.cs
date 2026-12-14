using ConwayApi.Api.Contracts;
using ConwayApi.Domain;
using ConwayApi.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ConwayApi.Api.Endpoints;

public static class BoardEndpoints
{
    public static RouteGroupBuilder MapBoardEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/boards").WithTags("Boards");

        group.MapPost(
                "",
                async (CreateBoardRequest request, IBoardService boardService, CancellationToken cancellationToken) =>
                {
                    var cells = request.LiveCells.Select(cell => new Cell(cell.X, cell.Y));
                    var board = await boardService.CreateAsync(cells, cancellationToken);

                    return TypedResults.Created(
                        $"/api/boards/{board.Id}",
                        new CreateBoardResponse(board.Id));
                })
            .WithName("CreateBoard")
            .WithSummary("Upload a board state")
            .WithDescription("Stores an initial board state and returns its unique identifier.")
            .Produces<CreateBoardResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapGet(
                "/{id:guid}",
                async Task<Results<Ok<BoardResponse>, NotFound>> (
                    Guid id,
                    IBoardService boardService,
                    CancellationToken cancellationToken) =>
                {
                    var board = await boardService.GetAsync(id, cancellationToken);
                    return board is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(ToBoardResponse(board));
                })
            .WithName("GetBoard")
            .WithSummary("Get an uploaded board")
            .WithDescription("Returns the stored initial state for the specified board.")
            .Produces<BoardResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet(
                "/{id:guid}/next",
                async Task<Results<Ok<BoardResponse>, NotFound>> (
                    Guid id,
                    IBoardService boardService,
                    CancellationToken cancellationToken) =>
                {
                    var board = await boardService.GetNextGenerationAsync(id, cancellationToken);
                    return board is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(ToBoardResponse(board));
                })
            .WithName("GetNextBoardState")
            .WithSummary("Get the next generation")
            .WithDescription("Advances one generation from the latest persisted board state.")
            .Produces<BoardResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet(
                "/{id:guid}/generations/{generations:int}",
                async Task<Results<Ok<BoardResponse>, NotFound, ProblemHttpResult>> (
                    Guid id,
                    int generations,
                    IBoardService boardService,
                    CancellationToken cancellationToken) =>
                {
                    if (generations is < 0 or > BoardService.MaximumGenerationCount)
                    {
                        return TypedResults.Problem(
                            title: "Invalid generation count",
                            detail: $"The generation count must be between 0 and {BoardService.MaximumGenerationCount}.",
                            statusCode: StatusCodes.Status400BadRequest);
                    }

                    var board = await boardService.GetGenerationsAheadAsync(
                        id,
                        generations,
                        cancellationToken);

                    return board is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(ToBoardResponse(board));
                })
            .WithName("GetBoardStateAfterGenerations")
            .WithSummary("Get a board state N generations ahead")
            .WithDescription($"Advances the latest persisted board state by N generations, up to {BoardService.MaximumGenerationCount} at a time.")
            .Produces<BoardResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapGet(
                "/{id:guid}/final",
                async Task<Results<Ok<FinalBoardResponse>, NotFound, ProblemHttpResult>> (
                    Guid id,
                    IBoardService boardService,
                    CancellationToken cancellationToken) =>
                {
                    var result = await boardService.GetFinalStateAsync(id, cancellationToken);
                    if (result is null)
                    {
                        return TypedResults.NotFound();
                    }

                    if (result.ReachedIterationLimit)
                    {
                        return TypedResults.Problem(
                            title: "No final state found",
                            detail: $"The board did not reach a stable state or cycle within {BoardService.MaximumFinalStateIterations} generations.",
                            statusCode: StatusCodes.Status422UnprocessableEntity);
                    }

                    var response = new FinalBoardResponse(
                        result.Board.Id,
                        result.Board.Generation,
                        ToCellResponses(result.Board),
                        result.IsStable ? BoardConclusion.Stable : BoardConclusion.Cycle,
                        result.CycleStartGeneration,
                        result.CycleLength);

                    return TypedResults.Ok(response);
                })
            .WithName("GetFinalBoardState")
            .WithSummary("Find the board's final stable or cyclic state")
            .WithDescription($"Starting from the latest persisted state, detects a stable state or repeated cycle within {BoardService.MaximumFinalStateIterations} generations.")
            .Produces<FinalBoardResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapDelete(
                "/{id:guid}",
                async Task<Results<NoContent, NotFound>> (
                    Guid id,
                    IBoardService boardService,
                    CancellationToken cancellationToken) =>
                {
                    var deleted = await boardService.DeleteAsync(id, cancellationToken);
                    return deleted
                        ? TypedResults.NoContent()
                        : TypedResults.NotFound();
                })
            .WithName("DeleteBoard")
            .WithSummary("Delete a board")
            .WithDescription("Deletes the stored board state identified by its ID.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);

        return group;
    }

    private static BoardResponse ToBoardResponse(Board board) =>
        new(board.Id, board.Generation, ToCellResponses(board));

    private static IReadOnlyCollection<CellResponse> ToCellResponses(Board board) =>
        board.LiveCells
            .OrderBy(cell => cell.Y)
            .ThenBy(cell => cell.X)
            .Select(cell => new CellResponse(cell.X, cell.Y))
            .ToArray();
}
