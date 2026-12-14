# Conway API

An ASP.NET Core Web API for storing and advancing Conway's Game of Life boards. A board is represented by the coordinates of its live cells; cells not listed are dead. The API stores board generations as JSON files.

## Run locally

From the repository root:

```powershell
dotnet run --project ConwayApi.Api
```

The configured development URLs are `http://localhost:5021` and `https://localhost:7158`. When running in the Development environment, the API also exposes its OpenAPI document and a Scalar API reference.

By default, board data is stored in `ConwayApi.Api/App_Data/Boards`. Set the `BoardStorage:Directory` configuration value to use a different directory.

## Board endpoints

All endpoints are under `/api/boards`.

| Method | Path | Description |
| --- | --- | --- |
| `POST` | `/api/boards` | Store a board and return its ID (`201 Created`). |
| `GET` | `/api/boards/{id}` | Get the board's initial state. |
| `GET` | `/api/boards/{id}/next` | Advance the latest stored state by one generation and return it. |
| `GET` | `/api/boards/{id}/generations/{generations}` | Advance the latest stored state by the requested number of generations (0–10,000). |
| `GET` | `/api/boards/{id}/final` | Search from the latest stored state for a stable state or cycle. |
| `DELETE` | `/api/boards/{id}` | Delete the board and its stored generations. |

Board responses contain an `id`, the `generation` number, and a `liveCells` array of `{ "x": ..., "y": ... }` coordinates. Live-cell coordinates are returned sorted by Y, then X.

### Create a board

```http
POST /api/boards
Content-Type: application/json

{
  "liveCells": [
    { "x": 0, "y": 1 },
    { "x": 1, "y": 1 },
    { "x": 2, "y": 1 }
  ]
}
```

The response contains the new board ID:

```json
{
  "id": "00000000-0000-0000-0000-000000000000"
}
```

Use the returned ID in the `{id}` path parameter for subsequent requests. Each advance is persisted, so later advance and final-state requests continue from the latest stored generation.

## Responses and limits

- Requests for an unknown board return `404 Not Found`.
- A generation count outside 0–10,000 returns `400 Bad Request`.
- The final-state search checks up to 5,000 generations. It returns `conclusion: "Stable"` when the state stops changing, or `conclusion: "Cycle"` with cycle start and length when a state repeats. If no stable state or cycle is found within the limit, it returns `422 Unprocessable Entity`.
- Board storage failures return `500 Internal Server Error` for invalid stored data or `503 Service Unavailable` when storage cannot be accessed.
