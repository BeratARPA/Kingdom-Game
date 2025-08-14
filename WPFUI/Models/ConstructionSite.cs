namespace WPFUI.Models
{
    /// <summary>
    /// Represents a building under construction
    /// </summary>
    public class ConstructionSite
    {
        public int X { get; set; }
        public int Y { get; set; }
        public BuildingType TargetBuildingType { get; set; }
        public float ConstructionTime { get; set; }
        public float ElapsedTime { get; set; }
        public float Progress => Math.Min(1f, ElapsedTime / ConstructionTime);
        public bool IsComplete => ElapsedTime >= ConstructionTime;

        // Construction times for different buildings (in seconds)
        public static Dictionary<BuildingType, float> ConstructionTimes = new()
        {
            { BuildingType.House, 3f },
            { BuildingType.Farm, 2f },
            { BuildingType.LumberMill, 4f },
            { BuildingType.CoalMine, 5f },
            { BuildingType.IronMine, 6f },
            { BuildingType.Barracks, 8f },
            { BuildingType.DefenseTower, 5f },
            { BuildingType.Wall, 1f }
        };

        public ConstructionSite(int x, int y, BuildingType buildingType)
        {
            X = x;
            Y = y;
            TargetBuildingType = buildingType;
            ConstructionTime = ConstructionTimes.GetValueOrDefault(buildingType, 3f);
            ElapsedTime = 0f;
        }

        public void Update(float deltaTime)
        {
            if (!IsComplete)
            {
                ElapsedTime += deltaTime;
            }
        }
    }
}