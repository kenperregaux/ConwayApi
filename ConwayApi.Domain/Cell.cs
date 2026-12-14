namespace ConwayApi.Domain;

public readonly record struct Cell(long X, long Y)
{
    /// <summary>
    /// Calculates the neighboring cells of the current cell in a 2D grid.
    /// Each cell has up to 8 neighbors (adjacent horizontally, vertically, and diagon
    /// </summary>
    /// <returns>An enumeration of the neighboring cells.</returns>
    public IEnumerable<Cell> GetNeighbors()
    {
        for (var xOffset = -1; xOffset <= 1; xOffset++)
        {
            for (var yOffset = -1; yOffset <= 1; yOffset++)
            {
                if (xOffset == 0 && yOffset == 0)
                {
                    continue;
                }

                yield return new Cell(
                    checked(X + xOffset),
                    checked(Y + yOffset));
            }
        }
    }
}
