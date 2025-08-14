using WPFUI.Models;

namespace WPFUI.AI
{   
    /// <summary>
    /// AI davranýþlarý için gerekli context bilgileri
    /// </summary>
    public class AIContext
    {
        public GameMap GameMap { get; set; }
        public List<Citizen> Citizens { get; set; }
        public List<Enemy> Enemies { get; set; }
        public ResourceManager ResourceManager { get; set; }
        public float DeltaTime { get; set; }
        
        // Citizen-specific context
        public Citizen? Self { get; set; }
        
        // Enemy-specific context  
        public Enemy? SelfEnemy { get; set; }
        
        // Shared spatial queries - ?? Performance optimization with spatial awareness
        public List<Citizen> NearbyCitizens { get; set; } = new();
        public List<Enemy> NearbyEnemies { get; set; } = new();
        public List<(int x, int y, BuildingType type)> NearbyBuildings { get; set; } = new();
        
        public AIContext(GameMap gameMap, List<Citizen> citizens, List<Enemy> enemies, ResourceManager resourceManager)
        {
            GameMap = gameMap;
            Citizens = citizens;
            Enemies = enemies;
            ResourceManager = resourceManager;
        }
        
        public void UpdateContext(Citizen citizen)
        {
            Self = citizen;
            SelfEnemy = null;
            UpdateSpatialQueries();
        }
        
        public void UpdateContext(Enemy enemy)
        {
            SelfEnemy = enemy;
            Self = null;
            UpdateSpatialQueries();
        }
        
        /// <summary>
        /// ?? Smart spatial query system - finds only relevant nearby entities
        /// </summary>
        private void UpdateSpatialQueries()
        {
            float x = Self?.X ?? SelfEnemy?.X ?? 0;
            float y = Self?.Y ?? SelfEnemy?.Y ?? 0;
            float searchRadius = 160f; // 5 tiles
            
            NearbyCitizens.Clear();
            NearbyEnemies.Clear();
            NearbyBuildings.Clear();
            
            // Find nearby citizens efficiently
            foreach (var citizen in Citizens)
            {
                if (citizen.IsAlive && citizen != Self)
                {
                    float dist = (citizen.X - x) * (citizen.X - x) + (citizen.Y - y) * (citizen.Y - y);
                    if (dist <= searchRadius * searchRadius)
                    {
                        NearbyCitizens.Add(citizen);
                    }
                }
            }
            
            // Find nearby enemies efficiently
            foreach (var enemy in Enemies)
            {
                if (enemy.IsAlive && enemy != SelfEnemy)
                {
                    float dist = (enemy.X - x) * (enemy.X - x) + (enemy.Y - y) * (enemy.Y - y);
                    if (dist <= searchRadius * searchRadius)
                    {
                        NearbyEnemies.Add(enemy);
                    }
                }
            }
            
            // Find nearby buildings efficiently
            int tileX = (int)(x / GameMap.TileSize);
            int tileY = (int)(y / GameMap.TileSize);
            int range = 8;
            
            for (int dy = -range; dy <= range; dy++)
            {
                for (int dx = -range; dx <= range; dx++)
                {
                    int checkX = tileX + dx;
                    int checkY = tileY + dy;
                    
                    if (checkX >= 0 && checkX < GameMap.Width && checkY >= 0 && checkY < GameMap.Height)
                    {
                        var building = GameMap.GetBuilding(checkX, checkY);
                        if (building != BuildingType.None)
                        {
                            NearbyBuildings.Add((checkX, checkY, building));
                        }
                    }
                }
            }
        }
    }
}