using System.Collections.Generic;
using UnityEngine;

namespace Seyren.Universe
{
    internal class Quadrant
    {
        public enum Direction
        {
            East,
            North,
            West,
            South
        }

        Direction direction;
        Vector2Int origin;

        public Quadrant(Direction direction, Vector2Int origin)
        {
            this.direction = direction;
            this.origin = origin;
        }

        /// <summary>A tile of the quadrant, (depth, column), on the grid.</summary>
        public Vector2Int Transform(Vector2Int tile)
        {
            Vector2Int transformed = Vector2Int.zero;
            switch (direction)
            {
                case Direction.East:
                    transformed = new Vector2Int(origin.x + tile.x, origin.y + tile.y);
                    break;
                case Direction.North:
                    transformed = new Vector2Int(origin.x - tile.y, origin.y + tile.x);
                    break;
                case Direction.West:
                    transformed = new Vector2Int(origin.x - tile.x, origin.y - tile.y);
                    break;
                case Direction.South:
                    transformed = new Vector2Int(origin.x + tile.y, origin.y - tile.x);
                    break;
            }

            return transformed;
        }
    }


    struct Row
    {
        public int Depth;
        public float StartSlope;
        public float EndSlope;

        public Row(int depth, float startSlope, float endSlope)
        {
            Depth = depth;
            StartSlope = startSlope;
            EndSlope = endSlope;
        }

        /// <summary>The first column of the row: the tiles whose centre is within its slopes, a tie taken.</summary>
        public int MinColumn => Mathf.FloorToInt(Depth * StartSlope + 0.5f);

        public int MaxColumn => Mathf.CeilToInt(Depth * EndSlope - 0.5f);

        public Row Next() => new Row(Depth + 1, StartSlope, EndSlope);
    }

    public class LightSource {
        public Vector2Int Location { get; set; }
        public int Radius { get; set; }
        public int Height { get; set; }
        public string ID => id;
        string id;

        public LightSource(string id, Vector2Int location, int radius, int height)
        {
            this.id = id;
            Location = location;
            Radius = radius;
            Height = height;
        }
    }

    public class Obstacle {
        public Vector2Int Position { get; set; }
        public int Size { get; set; }
        public string ID => id;
        string id;

        public Obstacle(string id, Vector2Int position, int size)
        {
            this.id = id;
            Position = position;
            Size = size;
        }
    }

    public class Tile {
        public TileType Type { get; set; }
        public float Height { get; set; }
        public Tile(TileType type, float height)
        {
            Type = type;
            Height = height;
        }
    }

    public enum TileType
    {
        Hidden = 0,
        Revealed = 1,
        Obstacle = 2,
    }

    /// <summary>
    /// Field of view on a grid by symmetric shadowcasting (https://www.albertford.com/shadowcasting): each light source reveals the tiles
    /// within its radius that it has a line to, and an obstacle hides what is behind it. An obstacle of height 0 (the default) blocks every
    /// source; one with a height blocks only a source lower than it. A tile is at (x, y), x below the width and y below the height.
    /// </summary>
    public class Shadowcaster
    {
        int width;
        int height;
        Dictionary<string, LightSource> lightSources;
        Tile[,] grid;
        // Whether a source sees the tile, obstacles too (a wall's face is seen); a revealed floor tile is also Revealed.
        bool[,] lit;
        Color[] colors;
        // The rows still to scan, reused from one quadrant to the next.
        readonly Stack<Row> rows = new Stack<Row>();

        public Shadowcaster(int width, int height)
        {
            this.width = width;
            this.height = height;
            grid = new Tile[width, height];
            lit = new bool[width, height];
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    grid[x, y] = new Tile(TileType.Hidden, 0);
                }
            }

            lightSources = new Dictionary<string, LightSource>();
        }

        public int Width => width;

        public int Height => height;

        public void RegisterLightSource(LightSource lightSource)
        {
            lightSources.Add(lightSource.ID, lightSource);
        }

        public void UnregisterLightSource(string id)
        {
            lightSources.Remove(id);
        }

        public void ClearLightSources()
        {
            lightSources.Clear();
        }

        /// <summary>Makes the square of tiles from (x - size, y - size) to (x + size, y + size) an obstacle of the height (0 blocks every source).</summary>
        public void AddObstacle(int x, int y, int size, float obstacleHeight = 0)
        {
            for (int i = x - size; i <= x + size; i++)
            {
                for (int j = y - size; j <= y + size; j++)
                {
                    if (!InGrid(i, j))
                    {
                        continue;
                    }
                    grid[i, j].Type = TileType.Obstacle;
                    grid[i, j].Height = obstacleHeight;
                }
            }
        }

        /// <summary>Makes every tile floor again, and hidden.</summary>
        public void ClearObstacles()
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    grid[x, y].Type = TileType.Hidden;
                    grid[x, y].Height = 0;
                    lit[x, y] = false;
                }
            }
        }

        public Tile GetCell(int x, int y)
        {
            return grid[x, y];
        }

        /// <summary>Whether a source saw the tile at the last <see cref="Compute"/>, an obstacle's included; false outside the grid.</summary>
        public bool IsVisible(int x, int y)
        {
            return InGrid(x, y) && lit[x, y];
        }

        public void Reset() {
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    lit[x, y] = false;
                    if (grid[x, y].Type != TileType.Obstacle)
                    {
                        grid[x, y].Type = TileType.Hidden;
                    }
                }
            }
        }

        /// <summary>
        /// The fog over each tile, row by row from y 0 (a texture's order, x + y * width): clear where a source sees, dark with the alpha
        /// where none does. The array is reused.
        /// </summary>
        public Color[] GetColors(float fogPlaneAlpha)
        {
            if (colors == null)
            {
                colors = new Color[width * height];
            }

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int visibility = lit[x, y] ? 1 : 0;

                    // The reason that the darker side is the revealed ones is to let users customize fog's color
                    colors[x + y * width] =
                    new Color(
                        1 - visibility,
                        1 - visibility,
                        1 - visibility,
                        (1 - visibility) * fogPlaneAlpha);
                }
            }

            return colors;
        }

        public void Compute()
        {
            foreach (var lightSource in lightSources)
            {
                ComputeFOV(lightSource.Value.Location, lightSource.Value.Radius, lightSource.Value.Height);
            }
        }

        private void ComputeFOV(Vector2Int origin, int lightRadius, int sourceHeight)
        {
            Reveal(origin);
            for (int i = 0; i < 4; i++)
            {
                Quadrant quadrant = new Quadrant((Quadrant.Direction)i, origin);

                rows.Clear();
                rows.Push(new Row(1, -1f, 1f));

                while (rows.Count > 0)
                {
                    Row row = rows.Pop();
                    if (row.Depth > lightRadius)
                    {
                        continue;
                    }

                    bool hasPrev = false;
                    bool prevWall = false;
                    int max = row.MaxColumn;
                    for (int column = row.MinColumn; column <= max; column++)
                    {
                        Vector2Int tile = new Vector2Int(row.Depth, column);
                        bool wall = IsWall(quadrant, tile, sourceHeight);
                        if (wall || IsSymmetric(row, tile))
                        {
                            Reveal(quadrant, tile, lightRadius);
                        }

                        if (hasPrev && prevWall && !wall)
                        {
                            row.StartSlope = Slope(tile);
                        }

                        if (hasPrev && !prevWall && wall)
                        {
                            Row next = row.Next();
                            next.EndSlope = Slope(tile);
                            rows.Push(next);
                        }

                        hasPrev = true;
                        prevWall = wall;
                    }

                    if (hasPrev && !prevWall)
                    {
                        rows.Push(row.Next());
                    }
                }
            }
        }

        private static float Slope(Vector2Int tile)
        {
            return ((2.0f * tile.y) - 1.0f) / (2.0f * tile.x);
        }

        // Outside the grid is a wall: nothing is seen past its edge.
        private bool IsWall(Quadrant quadrant, Vector2Int tile, int sourceHeight)
        {
            Vector2Int location = quadrant.Transform(tile);
            if (!InGrid(location.x, location.y))
            {
                return true;
            }

            Tile cell = grid[location.x, location.y];
            return cell.Type == TileType.Obstacle && (cell.Height <= 0 || sourceHeight < cell.Height);
        }

        private bool InGrid(int x, int y)
        {
            return x >= 0 && x < width && y >= 0 && y < height;
        }

        private void Reveal(Vector2Int location) {
            if (!InGrid(location.x, location.y))
            {
                return;
            }

            lit[location.x, location.y] = true;
            if (grid[location.x, location.y].Type != TileType.Obstacle)
            {
                grid[location.x, location.y].Type = TileType.Revealed;
            }
        }

        private void Reveal(Quadrant quadrant, Vector2Int tile, int sightRange)
        {
            if (tile.sqrMagnitude > sightRange * sightRange)
            {
                return;
            }

            Reveal(quadrant.Transform(tile));
        }

        private static bool IsSymmetric(Row row, Vector2Int tile)
        {
            return tile.y >= row.Depth * row.StartSlope
                && tile.y <= row.Depth * row.EndSlope;
        }
    }
}
