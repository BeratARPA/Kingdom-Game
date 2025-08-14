namespace WPFUI.Models
{
    /// <summary>
    /// Defines worker capacity and productivity for different building types
    /// </summary>
    public static class BuildingCapacity
    {
        /// <summary>
        /// Maximum number of workers each building type can employ
        /// </summary>
        public static readonly Dictionary<BuildingType, int> MaxWorkers = new()
        {
            { BuildingType.LumberMill, 3 },    // 3 workers for lumber production
            { BuildingType.CoalMine, 4 },      // 4 workers for coal mining
            { BuildingType.IronMine, 4 },      // 4 workers for iron mining
            { BuildingType.Farm, 2 },          // 2 workers for food production
            { BuildingType.Barracks, 3 },      // 3 trainees at a time
            { BuildingType.House, 0 },         // Houses don't employ workers
            { BuildingType.Wall, 0 },          // Walls don't employ workers
            { BuildingType.DefenseTower, 0 }   // Defense towers don't employ workers
        };

        /// <summary>
        /// Resource production multiplier per worker
        /// </summary>
        public static readonly Dictionary<BuildingType, float> ProductivityPerWorker = new()
        {
            { BuildingType.LumberMill, 2.0f },  // Each worker produces 2 wood per tick
            { BuildingType.CoalMine, 1.5f },    // Each worker produces 1.5 coal per tick
            { BuildingType.IronMine, 1.5f },    // Each worker produces 1.5 iron per tick
            { BuildingType.Farm, 3.0f },        // Each worker produces 3 food per tick
            { BuildingType.Barracks, 1.0f }     // Training efficiency
        };

        /// <summary>
        /// Get the maximum number of workers for a building type
        /// </summary>
        public static int GetMaxWorkers(BuildingType buildingType)
        {
            return MaxWorkers.TryGetValue(buildingType, out var capacity) ? capacity : 0;
        }

        /// <summary>
        /// Get the productivity per worker for a building type
        /// </summary>
        public static float GetProductivityPerWorker(BuildingType buildingType)
        {
            return ProductivityPerWorker.TryGetValue(buildingType, out var productivity) ? productivity : 0f;
        }

        /// <summary>
        /// Check if a building type can employ workers
        /// </summary>
        public static bool CanEmployWorkers(BuildingType buildingType)
        {
            return GetMaxWorkers(buildingType) > 0;
        }
    }
}