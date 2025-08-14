using WPFUI.Models;

namespace WPFUI.Services
{   
    public static class NavigationSystem
    {
        private static NavigationNode[,]? _grid;
        private static int _width;
        private static int _height;
        private static GameMap? _gameMap;

        // Anti-spam için cache
        private static readonly Dictionary<(int, int, int, int), (List<(int, int)>, DateTime)> _pathCache = new();
        private static readonly TimeSpan _cacheTimeout = TimeSpan.FromSeconds(2);

        public static void Initialize(GameMap gameMap)
        {
            _gameMap = gameMap;
            _width = gameMap.Width;
            _height = gameMap.Height;
            _grid = new NavigationNode[_height, _width];

            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    bool walkable = IsWalkable(gameMap.GetTile(x, y));
                    _grid[y, x] = new NavigationNode(x, y, walkable);
                }
            }

            _pathCache.Clear();
            DebugConsoleService.Log($"Navigation system initialized for {_width}x{_height} map");
        }

        public static void UpdateOccupancy(List<Citizen> citizens)
        {
            if (_grid == null) return;

            // Occupancy temizle
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    _grid[y, x].IsOccupied = false;
                }
            }

            // Citizens'ları işaretle
            foreach (var citizen in citizens)
            {
                int tileX = (int)(citizen.X / (_gameMap?.TileSize ?? 32));
                int tileY = (int)(citizen.Y / (_gameMap?.TileSize ?? 32));

                if (IsValidCoordinate(tileX, tileY))
                {
                    _grid[tileY, tileX].IsOccupied = true;
                }
            }
        }

        public static List<(int x, int y)> FindPath(int startX, int startY, int targetX, int targetY, bool avoidOthers = true)
        {
            if (_grid == null || _gameMap == null)
            {
                return new List<(int, int)>();
            }

            // Sınır kontrolü
            if (!IsValidCoordinate(startX, startY) || !IsValidCoordinate(targetX, targetY))
            {
                return new List<(int, int)>();
            }

            // Aynı pozisyondaysa
            if (startX == targetX && startY == targetY)
            {
                return new List<(int, int)>();
            }

            // Cache kontrolü - anti-spam
            var cacheKey = (startX, startY, targetX, targetY);
            if (_pathCache.TryGetValue(cacheKey, out var cached))
            {
                if (DateTime.Now - cached.Item2 < _cacheTimeout)
                {
                    return cached.Item1;
                }
                else
                {
                    _pathCache.Remove(cacheKey);
                }
            }

            // Hedef walkable değilse yakın yer bul
            if (!_grid[targetY, targetX].IsWalkable)
            {
                var nearbyTarget = FindNearestWalkable(targetX, targetY, 3);
                if (nearbyTarget.HasValue)
                {
                    targetX = nearbyTarget.Value.x;
                    targetY = nearbyTarget.Value.y;
                }
                else
                {
                    return CacheAndReturn(cacheKey, new List<(int, int)>());
                }
            }

            var result = AStar(startX, startY, targetX, targetY, avoidOthers);
            return CacheAndReturn(cacheKey, result);
        }

        private static List<(int x, int y)> CacheAndReturn((int, int, int, int) key, List<(int x, int y)> path)
        {
            _pathCache[key] = (path, DateTime.Now);

            // Cache temizliği
            if (_pathCache.Count > 100)
            {
                var expiredKeys = _pathCache.Where(kvp => DateTime.Now - kvp.Value.Item2 > _cacheTimeout)
                                           .Select(kvp => kvp.Key)
                                           .ToList();
                foreach (var expiredKey in expiredKeys)
                {
                    _pathCache.Remove(expiredKey);
                }
            }

            return path;
        }

        private static List<(int x, int y)> AStar(int startX, int startY, int targetX, int targetY, bool avoidOthers)
        {
            // Grid reset
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    _grid![y, x].Reset();
                }
            }

            var openSet = new List<NavigationNode>();
            var closedSet = new HashSet<NavigationNode>();

            var startNode = _grid[startY, startX];
            var targetNode = _grid[targetY, targetX];

            startNode.GCost = 0;
            startNode.HCost = GetDistance(startNode, targetNode);
            openSet.Add(startNode);

            int iterations = 0;
            const int maxIterations = 1000; // Anti-infinite loop

            while (openSet.Count > 0 && iterations < maxIterations)
            {
                iterations++;

                var currentNode = openSet.OrderBy(n => n.FCost).ThenBy(n => n.HCost).First();
                openSet.Remove(currentNode);
                closedSet.Add(currentNode);

                if (currentNode.Equals(targetNode))
                {
                    return ReconstructPath(startNode, targetNode);
                }

                foreach (var neighbor in GetNeighbors(currentNode))
                {
                    if (closedSet.Contains(neighbor)) continue;
                    if (!neighbor.IsWalkable) continue;
                    if (avoidOthers && neighbor.IsOccupied && !neighbor.Equals(targetNode)) continue;

                    float tentativeGCost = currentNode.GCost + GetDistance(currentNode, neighbor);

                    if (tentativeGCost < neighbor.GCost)
                    {
                        neighbor.Parent = currentNode;
                        neighbor.GCost = tentativeGCost;
                        neighbor.HCost = GetDistance(neighbor, targetNode);

                        if (!openSet.Contains(neighbor))
                        {
                            openSet.Add(neighbor);
                        }
                    }
                }
            }

            return new List<(int, int)>();
        }

        private static List<(int x, int y)> ReconstructPath(NavigationNode startNode, NavigationNode targetNode)
        {
            var path = new List<(int x, int y)>();
            var currentNode = targetNode;

            while (currentNode != null && !currentNode.Equals(startNode))
            {
                path.Add((currentNode.X, currentNode.Y));
                currentNode = currentNode.Parent;
            }

            path.Reverse();
            return path;
        }

        private static List<NavigationNode> GetNeighbors(NavigationNode node)
        {
            var neighbors = new List<NavigationNode>();

            // 8 yönlü hareket
            var directions = new (int dx, int dy)[]
            {
                (-1, -1), (0, -1), (1, -1),
                (-1,  0),          (1,  0),
                (-1,  1), (0,  1), (1,  1)
            };

            foreach (var (dx, dy) in directions)
            {
                int x = node.X + dx;
                int y = node.Y + dy;

                if (IsValidCoordinate(x, y))
                {
                    neighbors.Add(_grid![y, x]);
                }
            }

            return neighbors;
        }

        private static float GetDistance(NavigationNode a, NavigationNode b)
        {
            int dx = Math.Abs(a.X - b.X);
            int dy = Math.Abs(a.Y - b.Y);
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        private static bool IsValidCoordinate(int x, int y)
        {
            return x >= 0 && x < _width && y >= 0 && y < _height;
        }

        private static bool IsWalkable(TileType tileType)
        {
            return tileType switch
            {
                TileType.Grass => true,
                TileType.Forest => true,
                TileType.Water => false,
                TileType.Stone => false,
                TileType.Coal => false,
                TileType.IronOre => false,
                _ => false
            };
        }

        public static (int x, int y)? FindNearestWalkable(int centerX, int centerY, int maxRadius = 5)
        {
            if (_grid == null) return null;

            for (int radius = 1; radius <= maxRadius; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (Math.Abs(dx) + Math.Abs(dy) != radius) continue;

                        int x = centerX + dx;
                        int y = centerY + dy;

                        if (IsValidCoordinate(x, y) && _grid[y, x].IsWalkable)
                        {
                            return (x, y);
                        }
                    }
                }
            }

            return null;
        }       
    }
}
