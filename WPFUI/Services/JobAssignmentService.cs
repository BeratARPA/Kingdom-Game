using WPFUI.Models;
using WPFUI.Services;

namespace WPFUI.Services
{
    /// <summary>
    /// Manages manual job assignments for citizens to buildings
    /// </summary>
    public class JobAssignmentService
    {
        private readonly GameMap _gameMap;
        private readonly Dictionary<(int x, int y), List<int>> _buildingWorkers;
        private readonly Dictionary<int, (int x, int y, BuildingType building)> _citizenJobs;

        public JobAssignmentService(GameMap gameMap)
        {
            _gameMap = gameMap;
            _buildingWorkers = new Dictionary<(int x, int y), List<int>>();
            _citizenJobs = new Dictionary<int, (int x, int y, BuildingType building)>();
        }

        /// <summary>
        /// Get all buildings with their worker information
        /// </summary>
        public List<BuildingInfo> GetAllBuildings()
        {
            var buildings = new List<BuildingInfo>();

            for (int y = 0; y < _gameMap.Height; y++)
            {
                for (int x = 0; x < _gameMap.Width; x++)
                {
                    var buildingType = _gameMap.GetBuilding(x, y);
                    if (buildingType != BuildingType.None && BuildingCapacity.CanEmployWorkers(buildingType))
                    {
                        var workers = GetWorkersAtBuilding(x, y);
                        var maxWorkers = BuildingCapacity.GetMaxWorkers(buildingType);

                        buildings.Add(new BuildingInfo
                        {
                            X = x,
                            Y = y,
                            Type = buildingType,
                            CurrentWorkers = workers.Count,
                            MaxWorkers = maxWorkers,
                            WorkerIds = workers
                        });
                    }
                }
            }

            return buildings;
        }

        /// <summary>
        /// Assign a citizen to work at a specific building
        /// </summary>
        public bool AssignCitizenToBuilding(int citizenId, int buildingX, int buildingY, List<Citizen> allCitizens)
        {
            var buildingType = _gameMap.GetBuilding(buildingX, buildingY);
            
            if (buildingType == BuildingType.None || !BuildingCapacity.CanEmployWorkers(buildingType))
            {
                DebugConsoleService.LogError($"Building at ({buildingX}, {buildingY}) cannot employ workers");
                return false;
            }

            var citizen = allCitizens.FirstOrDefault(c => c.Id == citizenId && !c.IsSoldier && c.IsAlive);
            if (citizen == null)
            {
                DebugConsoleService.LogError($"Citizen {citizenId} not found, is a soldier, or is dead");
                return false;
            }

            // Check if building has capacity
            var currentWorkers = GetWorkersAtBuilding(buildingX, buildingY);
            var maxWorkers = BuildingCapacity.GetMaxWorkers(buildingType);

            if (currentWorkers.Count >= maxWorkers)
            {
                DebugConsoleService.LogWarning($"Building at ({buildingX}, {buildingY}) is at full capacity ({maxWorkers} workers)");
                return false;
            }

            // Remove citizen from previous job if any
            UnassignCitizen(citizenId);

            // Assign new job
            var buildingKey = (buildingX, buildingY);
            if (!_buildingWorkers.ContainsKey(buildingKey))
            {
                _buildingWorkers[buildingKey] = new List<int>();
            }

            _buildingWorkers[buildingKey].Add(citizenId);
            _citizenJobs[citizenId] = (buildingX, buildingY, buildingType);

            // Update citizen's work assignment
            citizen.AssignWork(buildingType, buildingX, buildingY);
            
            // Force citizen to go to work immediately
            citizen.State = CitizenState.Moving;
            citizen.NavigateToPosition(buildingX, buildingY);

            DebugConsoleService.Log($"? Citizen {citizenId} manually assigned to {buildingType} at ({buildingX}, {buildingY})");
            return true;
        }

        /// <summary>
        /// Remove a citizen from their current job
        /// </summary>
        public bool UnassignCitizen(int citizenId)
        {
            if (!_citizenJobs.TryGetValue(citizenId, out var currentJob))
            {
                return false; // Citizen wasn't assigned to any job
            }

            var buildingKey = (currentJob.x, currentJob.y);
            if (_buildingWorkers.TryGetValue(buildingKey, out var workers))
            {
                workers.Remove(citizenId);
                if (workers.Count == 0)
                {
                    _buildingWorkers.Remove(buildingKey);
                }
            }

            _citizenJobs.Remove(citizenId);
            DebugConsoleService.Log($"?? Citizen {citizenId} unassigned from {currentJob.building} at ({currentJob.x}, {currentJob.y})");
            return true;
        }

        /// <summary>
        /// Get all worker IDs assigned to a specific building
        /// </summary>
        public List<int> GetWorkersAtBuilding(int x, int y)
        {
            var buildingKey = (x, y);
            return _buildingWorkers.TryGetValue(buildingKey, out var workers) ? new List<int>(workers) : new List<int>();
        }

        /// <summary>
        /// Get the job information for a specific citizen
        /// </summary>
        public (int x, int y, BuildingType building)? GetCitizenJob(int citizenId)
        {
            return _citizenJobs.TryGetValue(citizenId, out var job) ? job : null;
        }

        /// <summary>
        /// Get all unemployed citizens (not soldiers, alive, and not assigned to any job)
        /// </summary>
        public List<Citizen> GetUnemployedCitizens(List<Citizen> allCitizens)
        {
            return allCitizens.Where(c => !c.IsSoldier && c.IsAlive && !_citizenJobs.ContainsKey(c.Id)).ToList();
        }

        /// <summary>
        /// Clean up assignments for dead or non-existent citizens
        /// </summary>
        public void CleanupAssignments(List<Citizen> allCitizens)
        {
            var aliveCitizenIds = allCitizens.Where(c => c.IsAlive && !c.IsSoldier).Select(c => c.Id).ToHashSet();
            var deadAssignments = _citizenJobs.Keys.Where(id => !aliveCitizenIds.Contains(id)).ToList();

            foreach (var citizenId in deadAssignments)
            {
                UnassignCitizen(citizenId);
                DebugConsoleService.Log($"?? Cleaned up dead/soldier citizen {citizenId} from job assignments");
            }

            // Also clean up citizens who became soldiers
            var soldierAssignments = allCitizens.Where(c => c.IsSoldier && _citizenJobs.ContainsKey(c.Id)).Select(c => c.Id).ToList();
            foreach (var soldierCitizenId in soldierAssignments)
            {
                UnassignCitizen(soldierCitizenId);
                DebugConsoleService.Log($"??? Cleaned up new soldier {soldierCitizenId} from civilian job assignments");
            }
        }

        /// <summary>
        /// Calculate total resource production based on current assignments
        /// Enhanced to provide accurate production rates
        /// </summary>
        public Dictionary<BuildingType, float> CalculateProductionRates()
        {
            var production = new Dictionary<BuildingType, float>();

            foreach (var ((x, y), workers) in _buildingWorkers)
            {
                var buildingType = _gameMap.GetBuilding(x, y);
                if (buildingType == BuildingType.None) continue;

                var productivityPerWorker = BuildingCapacity.GetProductivityPerWorker(buildingType);
                var totalProduction = workers.Count * productivityPerWorker;

                if (production.ContainsKey(buildingType))
                {
                    production[buildingType] += totalProduction;
                }
                else
                {
                    production[buildingType] = totalProduction;
                }
            }

            return production;
        }

        /// <summary>
        /// Move citizen to a different building
        /// </summary>
        public bool MoveCitizenToBuilding(int citizenId, int newBuildingX, int newBuildingY, List<Citizen> allCitizens)
        {
            UnassignCitizen(citizenId);
            return AssignCitizenToBuilding(citizenId, newBuildingX, newBuildingY, allCitizens);
        }

        /// <summary>
        /// Get detailed assignment statistics
        /// </summary>
        public string GetAssignmentStatistics()
        {
            var totalBuildings = _buildingWorkers.Count;
            var totalAssignedWorkers = _citizenJobs.Count;
            var buildingTypeStats = _buildingWorkers
                .GroupBy(kvp => _gameMap.GetBuilding(kvp.Key.x, kvp.Key.y))
                .ToDictionary(g => g.Key, g => g.Sum(kvp => kvp.Value.Count));

            var stats = $"?? Assignment Statistics:\n";
            stats += $"  Total Buildings with Workers: {totalBuildings}\n";
            stats += $"  Total Assigned Workers: {totalAssignedWorkers}\n";
            
            foreach (var (buildingType, workerCount) in buildingTypeStats)
            {
                stats += $"  {buildingType}: {workerCount} workers\n";
            }

            return stats;
        }

        /// <summary>
        /// Force refresh all citizen work assignments to ensure they go to work
        /// </summary>
        public void ForceRefreshAssignments(List<Citizen> allCitizens)
        {
            foreach (var (citizenId, job) in _citizenJobs)
            {
                var citizen = allCitizens.FirstOrDefault(c => c.Id == citizenId && c.IsAlive && !c.IsSoldier);
                if (citizen != null)
                {
                    // Ensure citizen knows their assignment
                    citizen.AssignWork(job.building, job.x, job.y);
                    
                    // If citizen is idle, send them to work
                    if (citizen.State == CitizenState.Idle || citizen.State == CitizenState.Moving)
                    {
                        citizen.NavigateToPosition(job.x, job.y);
                        citizen.State = CitizenState.Moving;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Information about a building and its workers
    /// </summary>
    public class BuildingInfo
    {
        public int X { get; set; }
        public int Y { get; set; }
        public BuildingType Type { get; set; }
        public int CurrentWorkers { get; set; }
        public int MaxWorkers { get; set; }
        public List<int> WorkerIds { get; set; } = new();
        
        public bool HasCapacity => CurrentWorkers < MaxWorkers;
        public float UtilizationPercentage => MaxWorkers > 0 ? (float)CurrentWorkers / MaxWorkers * 100f : 0f;
        
        // UI display helper
        public string DisplayText => $"{Type} ({X},{Y}) - {CurrentWorkers}/{MaxWorkers} workers";
        public string WorkerDisplay => CurrentWorkers > 0 ? $"Workers: {string.Join(", ", WorkerIds)}" : "No workers assigned";
    }
}