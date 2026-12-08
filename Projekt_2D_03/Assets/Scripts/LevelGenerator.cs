using System.Collections.Generic;
using UnityEngine;

namespace ArcticPenguin2D
{
    /// <summary>
    /// Procedurally generates the large 2D snow map each run:
    /// - Seamless tiled snow ground & boundary walls
    /// - Random labyrinth-style obstacle segments (ice boulders, snow trees, wooden fences)
    /// - Slowing snowdrifts (bushes)
    /// - Sea lion ice-hole hazards
    /// - Golden fish collectibles placed strictly on BFS-reachable tiles
    /// </summary>
    public class LevelGenerator : MonoBehaviour
    {
        [Header("Map Dimensions")]
        [SerializeField] private int gridCols = 21;
        [SerializeField] private int gridRows = 21;
        [SerializeField] private float cellSize = 2.0f;

        [Header("Generation Counts")]
        [SerializeField] private int mazeWallSegments = 14;
        [SerializeField] private int scatteredObstacles = 18;
        [SerializeField] private int slowZoneCount = 12;
        [SerializeField] private int hazardCount = 9;
        [SerializeField] private int fishCount = 10;

        [Header("Prefabs & Ground")]
        [SerializeField] private Sprite groundSprite;
        [SerializeField] private GameObject[] obstaclePrefabs;
        [SerializeField] private GameObject slowZonePrefab;
        [SerializeField] private GameObject hazardPrefab;
        [SerializeField] private GameObject fishPrefab;

        private enum CellType
        {
            Empty,
            SolidObstacle,
            SlowZone,
            Hazard,
            Fish
        }

        private CellType[,] _grid;
        private Transform _levelRoot;
        private readonly List<GameObject> _spawnedFish = new List<GameObject>();

        public float MapWidth => gridCols * cellSize;
        public float MapHeight => gridRows * cellSize;
        public int GridCols => gridCols;
        public int GridRows => gridRows;
        public Vector3 SafeSpawnPosition => CellToWorld(gridCols / 2, gridRows / 2);
        public IReadOnlyList<GameObject> SpawnedFish => _spawnedFish;

        public bool IsSolidCell(int col, int row)
        {
            if (col < 0 || col >= gridCols || row < 0 || row >= gridRows) return true;
            return _grid[col, row] == CellType.SolidObstacle;
        }

        public bool IsHazardCell(int col, int row)
        {
            if (col < 0 || col >= gridCols || row < 0 || row >= gridRows) return false;
            return _grid[col, row] == CellType.Hazard;
        }

        public Vector2 WorldToNormalized(Vector3 worldPos)
        {
            float nx = (worldPos.x + MapWidth * 0.5f) / MapWidth;
            float ny = (worldPos.y + MapHeight * 0.5f) / MapHeight;
            return new Vector2(Mathf.Clamp01(nx), Mathf.Clamp01(ny));
        }

        public int GenerateLevel()
        {
            ClearLevel();

            _levelRoot = new GameObject("GeneratedLevel").transform;
            _levelRoot.SetParent(transform, false);

            _grid = new CellType[gridCols, gridRows];
            _spawnedFish.Clear();

            CreateGroundAndWalls();

            int centerCol = gridCols / 2;
            int centerRow = gridRows / 2;

            // 1. Place maze-like obstacle segments
            for (int s = 0; s < mazeWallSegments; s++)
            {
                int len = Random.Range(2, 5);
                bool horizontal = Random.value > 0.5f;
                int startCol = Random.Range(1, gridCols - 1);
                int startRow = Random.Range(1, gridRows - 1);

                GameObject prefab = PickRandomObstaclePrefab();
                for (int i = 0; i < len; i++)
                {
                    int c = horizontal ? startCol + i : startCol;
                    int r = horizontal ? startRow : startRow + i;
                    if (!InBounds(c, r) || IsInSafeZone(c, r, centerCol, centerRow, 2)) continue;
                    if (_grid[c, r] != CellType.Empty) continue;

                    _grid[c, r] = CellType.SolidObstacle;
                    SpawnAtCell(prefab, c, r, horizontal ? 0f : 90f, isFence: prefab != null && prefab.name.Contains("Fence"));
                }
            }

            // 2. Place scattered single obstacles
            int placedObs = 0;
            for (int tries = 0; tries < scatteredObstacles * 6 && placedObs < scatteredObstacles; tries++)
            {
                int c = Random.Range(0, gridCols);
                int r = Random.Range(0, gridRows);
                if (IsInSafeZone(c, r, centerCol, centerRow, 2) || _grid[c, r] != CellType.Empty) continue;

                _grid[c, r] = CellType.SolidObstacle;
                GameObject prefab = PickRandomObstaclePrefab();
                SpawnAtCell(prefab, c, r, Random.Range(0f, 360f), isFence: prefab != null && prefab.name.Contains("Fence"));
                placedObs++;
            }

            // 3. BFS from spawn to find all reachable cells
            List<Vector2Int> reachable = ComputeReachableCells(centerCol, centerRow);

            // Shuffle reachable cells (excluding spawn safe zone)
            List<Vector2Int> candidates = new List<Vector2Int>();
            foreach (var cell in reachable)
            {
                if (!IsInSafeZone(cell.x, cell.y, centerCol, centerRow, 1))
                {
                    candidates.Add(cell);
                }
            }
            Shuffle(candidates);

            int cursor = 0;

            // 4. Place Golden Fish on reachable cells with spacing
            int placedFish = 0;
            List<Vector2Int> fishCells = new List<Vector2Int>();
            for (int pass = 0; pass < 2 && placedFish < fishCount; pass++)
            {
                float minDist = pass == 0 ? 3.5f : 1.5f;
                for (int i = 0; i < candidates.Count && placedFish < fishCount; i++)
                {
                    Vector2Int cell = candidates[i];
                    if (_grid[cell.x, cell.y] != CellType.Empty) continue;
                    if (IsTooClose(cell, fishCells, minDist)) continue;

                    _grid[cell.x, cell.y] = CellType.Fish;
                    fishCells.Add(cell);
                    GameObject fishObj = SpawnAtCell(fishPrefab, cell.x, cell.y, Random.Range(-20f, 20f), false);
                    if (fishObj != null) _spawnedFish.Add(fishObj);
                    placedFish++;
                }
            }

            // 5. Place Sea Lion Ice Holes away from immediate spawn
            int placedHazards = 0;
            while (cursor < candidates.Count && placedHazards < hazardCount)
            {
                Vector2Int cell = candidates[cursor++];
                if (_grid[cell.x, cell.y] != CellType.Empty) continue;
                if (IsInSafeZone(cell.x, cell.y, centerCol, centerRow, 2)) continue;

                _grid[cell.x, cell.y] = CellType.Hazard;
                SpawnAtCell(hazardPrefab, cell.x, cell.y, 0f, false);
                placedHazards++;
            }

            // 6. Place Slowing Snowdrifts / Bushes
            int placedSlow = 0;
            while (cursor < candidates.Count && placedSlow < slowZoneCount)
            {
                Vector2Int cell = candidates[cursor++];
                if (_grid[cell.x, cell.y] != CellType.Empty) continue;

                _grid[cell.x, cell.y] = CellType.SlowZone;
                SpawnAtCell(slowZonePrefab, cell.x, cell.y, Random.Range(0f, 360f), false);
                placedSlow++;
            }

            return placedFish;
        }

        public void ClearLevel()
        {
            if (_levelRoot != null)
            {
                Destroy(_levelRoot.gameObject);
                _levelRoot = null;
            }
            _spawnedFish.Clear();
        }

        private void CreateGroundAndWalls()
        {
            // Tiled seamless snow ground
            if (groundSprite != null)
            {
                GameObject ground = new GameObject("SnowGround");
                ground.transform.SetParent(_levelRoot, false);
                ground.transform.position = Vector3.zero;
                SpriteRenderer sr = ground.AddComponent<SpriteRenderer>();
                sr.sprite = groundSprite;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(MapWidth + 12f, MapHeight + 12f);
                sr.sortingOrder = -10;
            }

            // 4 Solid Boundary Walls
            float hw = MapWidth * 0.5f;
            float hh = MapHeight * 0.5f;
            float thickness = 2f;

            CreateWall("Wall_Top", new Vector2(0f, hh + thickness * 0.5f), new Vector2(MapWidth + thickness * 2f, thickness));
            CreateWall("Wall_Bottom", new Vector2(0f, -hh - thickness * 0.5f), new Vector2(MapWidth + thickness * 2f, thickness));
            CreateWall("Wall_Left", new Vector2(-hw - thickness * 0.5f, 0f), new Vector2(thickness, MapHeight));
            CreateWall("Wall_Right", new Vector2(hw + thickness * 0.5f, 0f), new Vector2(thickness, MapHeight));
        }

        private void CreateWall(string wallName, Vector2 pos, Vector2 size)
        {
            GameObject wall = new GameObject(wallName);
            wall.transform.SetParent(_levelRoot, false);
            wall.transform.position = pos;
            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private GameObject PickRandomObstaclePrefab()
        {
            if (obstaclePrefabs == null || obstaclePrefabs.Length == 0) return null;
            return obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];
        }

        private GameObject SpawnAtCell(GameObject prefab, int col, int row, float angleZ, bool isFence)
        {
            if (prefab == null) return null;
            Vector3 pos = CellToWorld(col, row);
            Quaternion rot = isFence ? Quaternion.Euler(0f, 0f, angleZ) : Quaternion.Euler(0f, 0f, angleZ * 0.15f);
            return Instantiate(prefab, pos, rot, _levelRoot);
        }

        private Vector3 CellToWorld(int col, int row)
        {
            float x = (col - gridCols * 0.5f + 0.5f) * cellSize;
            float y = (row - gridRows * 0.5f + 0.5f) * cellSize;
            return new Vector3(x, y, 0f);
        }

        private bool InBounds(int col, int row) => col >= 0 && col < gridCols && row >= 0 && row < gridRows;

        private static bool IsInSafeZone(int col, int row, int centerCol, int centerRow, int radius)
        {
            return Mathf.Abs(col - centerCol) <= radius && Mathf.Abs(row - centerRow) <= radius;
        }

        private List<Vector2Int> ComputeReachableCells(int startCol, int startRow)
        {
            List<Vector2Int> result = new List<Vector2Int>();
            bool[,] visited = new bool[gridCols, gridRows];
            Queue<Vector2Int> queue = new Queue<Vector2Int>();

            visited[startCol, startRow] = true;
            queue.Enqueue(new Vector2Int(startCol, startRow));

            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };

            while (queue.Count > 0)
            {
                Vector2Int cur = queue.Dequeue();
                result.Add(cur);

                for (int i = 0; i < 4; i++)
                {
                    int nx = cur.x + dx[i];
                    int ny = cur.y + dy[i];
                    if (!InBounds(nx, ny) || visited[nx, ny]) continue;
                    if (_grid[nx, ny] == CellType.SolidObstacle) continue;

                    visited[nx, ny] = true;
                    queue.Enqueue(new Vector2Int(nx, ny));
                }
            }

            return result;
        }

        private static bool IsTooClose(Vector2Int cell, List<Vector2Int> existing, float minDist)
        {
            float sqr = minDist * minDist;
            foreach (var other in existing)
            {
                if ((cell - other).sqrMagnitude < sqr) return true;
            }
            return false;
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
