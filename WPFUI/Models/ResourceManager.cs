using WPFUI.Services;
using WPFUI.ViewModels;

namespace WPFUI.Models
{
    public class ResourceManager : ViewModelBase
    {
        private int _population;
        public int Population { get => _population; set { _population = value; OnPropertyChanged(); } }

        private int _wood;
        public int Wood { get => _wood; private set { _wood = value; OnPropertyChanged(); } }

        private int _coal;
        public int Coal { get => _coal; private set { _coal = value; OnPropertyChanged(); } }

        private int _iron;
        public int Iron { get => _iron; private set { _iron = value; OnPropertyChanged(); } }

        private int _food;
        public int Food { get => _food; private set { _food = value; OnPropertyChanged(); } }

        // Resource Capacity
        public Dictionary<ResourceType, int> ResourceCapacity { get; set; } = new()
        {
            { ResourceType.Wood, 1000 },
            { ResourceType.Coal, 500 },
            { ResourceType.Iron, 500 },
            { ResourceType.Food, 500 }
        };

        // Clean Building Costs - Only the specified buildings
        public static Dictionary<BuildingType, Dictionary<ResourceType, int>> BuildingCosts = new()
        {
            // Resource Production Buildings
            { BuildingType.Farm, new() { { ResourceType.Wood, 50 }, { ResourceType.Iron, 20 } } },
            { BuildingType.LumberMill, new() { { ResourceType.Wood, 30 } } },
            { BuildingType.CoalMine, new() { { ResourceType.Wood, 40 }, { ResourceType.Iron, 15 } } },
            { BuildingType.IronMine, new() { { ResourceType.Wood, 50 }, { ResourceType.Coal, 20 } } },
            
            // Residential
            { BuildingType.House, new() { { ResourceType.Wood, 60 }, { ResourceType.Iron, 25 } } },
            
            // Military
            { BuildingType.Barracks, new() { { ResourceType.Wood, 100 }, { ResourceType.Iron, 50 }, { ResourceType.Coal, 30 } } },
            
            // Defense Buildings
            { BuildingType.Wall, new() { { ResourceType.Wood, 20 }, { ResourceType.Iron, 10 } } },
            { BuildingType.DefenseTower, new() { { ResourceType.Wood, 80 }, { ResourceType.Iron, 40 }, { ResourceType.Coal, 20 } } }
        };

        public void AddWood(int amount)
        {
            Wood = Math.Min(Wood + amount, ResourceCapacity[ResourceType.Wood]);
        }

        public void AddCoal(int amount)
        {
            Coal = Math.Min(Coal + amount, ResourceCapacity[ResourceType.Coal]);
        }

        public void AddIron(int amount)
        {
            Iron = Math.Min(Iron + amount, ResourceCapacity[ResourceType.Iron]);
        }

        public void AddFood(int amount)
        {
            Food = Math.Min(Food + amount, ResourceCapacity[ResourceType.Food]);
        }

        // Resource consumption
        public bool ConsumeResources(Dictionary<ResourceType, int> cost)
        {
            // Check if enough resources available
            if (!HasEnoughResources(cost))
            {
                return false;
            }

            // Consume resources
            foreach (var kvp in cost)
            {
                switch (kvp.Key)
                {
                    case ResourceType.Wood:
                        _wood = Math.Max(0, _wood - kvp.Value);
                        OnPropertyChanged(nameof(Wood));
                        break;
                    case ResourceType.Coal:
                        _coal = Math.Max(0, _coal - kvp.Value);
                        OnPropertyChanged(nameof(Coal));
                        break;
                    case ResourceType.Iron:
                        _iron = Math.Max(0, _iron - kvp.Value);
                        OnPropertyChanged(nameof(Iron));
                        break;
                    case ResourceType.Food:
                        _food = Math.Max(0, _food - kvp.Value);
                        OnPropertyChanged(nameof(Food));
                        break;
                }
            }

            return true;
        }

        public bool HasEnoughResources(Dictionary<ResourceType, int> required)
        {
            return required.All(kvp => GetResourceAmount(kvp.Key) >= kvp.Value);
        }

        public int GetResourceAmount(ResourceType type)
        {
            return type switch
            {
                ResourceType.Wood => Wood,
                ResourceType.Coal => Coal,
                ResourceType.Iron => Iron,
                ResourceType.Food => Food,
                _ => 0
            };
        }

        // Food consumption per citizen
        public void ConsumeFoodForPopulation()
        {
            int foodNeeded = Math.Max(1, Population / 3); // 1 food per 3 citizens

            if (Food >= foodNeeded)
            {
                _food = Math.Max(0, _food - foodNeeded);
                OnPropertyChanged(nameof(Food));
            }
            else
            {
                // Not enough food!
                _food = 0;
                OnPropertyChanged(nameof(Food));
            }
        }

        /// <summary>
        /// Generate resources based on manual job assignments
        /// </summary>
        public void ProduceResourcesFromJobs(JobAssignmentService jobAssignmentService)
        {
            if (jobAssignmentService == null) return;

            var productionRates = jobAssignmentService.CalculateProductionRates();

            foreach (var (buildingType, totalProduction) in productionRates)
            {
                int productionAmount = (int)Math.Round(totalProduction);

                switch (buildingType)
                {
                    case BuildingType.LumberMill:
                        AddWood(productionAmount);
                        if (productionAmount > 0)
                            DebugConsoleService.Log($"🌲 Lumber Mills produced {productionAmount} Wood");
                        break;
                    case BuildingType.CoalMine:
                        AddCoal(productionAmount);
                        if (productionAmount > 0)
                            DebugConsoleService.Log($"⚫ Coal Mines produced {productionAmount} Coal");
                        break;
                    case BuildingType.IronMine:
                        AddIron(productionAmount);
                        if (productionAmount > 0)
                            DebugConsoleService.Log($"🔩 Iron Mines produced {productionAmount} Iron");
                        break;
                    case BuildingType.Farm:
                        AddFood(productionAmount);
                        if (productionAmount > 0)
                            DebugConsoleService.Log($"🍞 Farms produced {productionAmount} Food");
                        break;
                }
            }
        }

        // Starting resources - Balanced for clean work-based production
        public void GiveStartingResources()
        {
            _wood = 300;     // Starting wood for initial buildings
            _coal = 80;      // Starting coal
            _iron = 120;     // Starting iron
            _food = 500;     // Starting food (important for population)

            OnPropertyChanged(nameof(Wood));
            OnPropertyChanged(nameof(Coal));
            OnPropertyChanged(nameof(Iron));
            OnPropertyChanged(nameof(Food));

            DebugConsoleService.Log("💰 Starting resources granted: Wood 300, Coal 80, Iron 120, Food 500");
            DebugConsoleService.Log("🏭 Build production buildings and assign citizens to work for resources!");
        }
    }
}