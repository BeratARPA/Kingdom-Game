using WPFUI.Models;
using WPFUI.Services;

namespace WPFUI.AI
{
    /// <summary>
    /// ?? Advanced AI Manager - Manual Job Assignment Version
    /// AI handles safety, combat, and basic needs - NO automatic job assignment
    /// </summary>
    public class AdvancedAIManager
    {
        private readonly AIContext _context;
        
        // House assignments for safety
        private readonly Dictionary<int, (int x, int y)> _citizenHouses = new();
        
        // Barracks management for soldier training - only manual assignment
        private readonly Dictionary<(int x, int y), List<int>> _barracksTrainees = new();
        private const int MaxTraineesPerBarracks = 3;
        private const float TrainingDuration = 30f; // 30 seconds to train a soldier
        
        // Performance optimization
        private float _updateTimer = 0f;
        private const float UpdateInterval = 0.1f; // 10 FPS for AI decisions
        
        public AdvancedAIManager(GameMap gameMap, List<Citizen> citizens, List<Enemy> enemies, ResourceManager resourceManager)
        {
            _context = new AIContext(gameMap, citizens, enemies, resourceManager);
            AssignHousesToCitizens(citizens);
            InitializeBarracks();
        }
        
        private void InitializeBarracks()
        {
            for (int y = 0; y < _context.GameMap.Height; y++)
            {
                for (int x = 0; x < _context.GameMap.Width; x++)
                {
                    if (_context.GameMap.GetBuilding(x, y) == BuildingType.Barracks)
                    {
                        _barracksTrainees[(x, y)] = new List<int>();
                    }
                }
            }
        }
        
        private void AssignHousesToCitizens(List<Citizen> citizens)
        {
            var houses = new List<(int x, int y)>();
            
            // Find all houses on the map
            for (int y = 0; y < _context.GameMap.Height; y++)
            {
                for (int x = 0; x < _context.GameMap.Width; x++)
                {
                    if (_context.GameMap.GetBuilding(x, y) == BuildingType.House)
                    {
                        houses.Add((x, y));
                    }
                }
            }
            
            // Assign houses to citizens
            for (int i = 0; i < citizens.Count && i < houses.Count; i++)
            {
                _citizenHouses[citizens[i].Id] = houses[i];
                DebugConsoleService.Log($"?? Citizen {citizens[i].Id} assigned to house at ({houses[i].x}, {houses[i].y})");
            }
        }
        
        public void Update(float deltaTime, List<Citizen> citizens, List<Enemy> enemies)
        {
            _updateTimer += deltaTime;
            if (_updateTimer < UpdateInterval) return;
            
            _updateTimer = 0f;
            
            // Update citizens with AI (NO AUTOMATIC JOB ASSIGNMENT)
            foreach (var citizen in citizens.Where(c => c.IsAlive))
            {
                UpdateCitizenAI(citizen, deltaTime);
            }
            
            // Update enemies with AI
            foreach (var enemy in enemies.Where(e => e.IsAlive))
            {
                UpdateEnemyAI(enemy, deltaTime);
            }
        }
        
        private void UpdateCitizenAI(Citizen citizen, float deltaTime)
        {
            _context.UpdateContext(citizen);
            _context.DeltaTime = deltaTime;
            
            if (!citizen.IsAlive) return;
            
            // Check if kingdom is under attack
            bool isUnderAttack = _context.Enemies.Any(e => e.IsAlive);
            
            if (citizen.IsSoldier)
            {
                UpdateSoldierAI(citizen, isUnderAttack);
            }
            else
            {
                UpdateCivilianAI(citizen, isUnderAttack);
            }
        }
        
        private void UpdateCivilianAI(Citizen citizen, bool isUnderAttack)
        {
            // Priority 1: Immediate flee response when war starts
            if (isUnderAttack && !citizen.IsInSafety)
            {
                // Cancel any work immediately during attack
                if (citizen.WorkPlace != BuildingType.None)
                {
                    DebugConsoleService.Log($"?? Citizen {citizen.Id} abandoning work due to attack!");
                    citizen.WorkPlace = BuildingType.None;
                    citizen.WorkPlaceX = -1;
                    citizen.WorkPlaceY = -1;
                }
                
                if (_citizenHouses.TryGetValue(citizen.Id, out var house))
                {
                    // Go to assigned house immediately
                    if (Math.Abs(citizen.TileX - house.x) <= 1 && Math.Abs(citizen.TileY - house.y) <= 1)
                    {
                        citizen.State = CitizenState.InSafety;
                        citizen.IsInSafety = true;
                        citizen.CurrentPath.Clear();
                        DebugConsoleService.Log($"?? Citizen {citizen.Id} is safe in house at ({house.x}, {house.y})");
                        return;
                    }
                    else
                    {
                        citizen.NavigateToPosition(house.x, house.y);
                        citizen.State = CitizenState.Fleeing;
                        DebugConsoleService.Log($"?? Citizen {citizen.Id} running to house at ({house.x}, {house.y})!");
                        return;
                    }
                }
                else
                {
                    // No house assigned, just panic and hide randomly
                    var random = new Random();
                    int safeX = Math.Clamp(citizen.TileX + random.Next(-3, 3), 1, _context.GameMap.Width - 2);
                    int safeY = Math.Clamp(citizen.TileY + random.Next(-3, 3), 1, _context.GameMap.Height - 2);
                    citizen.NavigateToPosition(safeX, safeY);
                    citizen.State = CitizenState.Fleeing;
                    DebugConsoleService.Log($"?? Citizen {citizen.Id} has no house, fleeing randomly!");
                    return;
                }
            }
            
            // Priority 2: Stay hidden during attack - recover while hiding
            if (isUnderAttack && citizen.IsInSafety)
            {
                citizen.State = CitizenState.InSafety;
                // Recover faster while hiding
                citizen.Energy = Math.Min(100f, citizen.Energy + 20f * _context.DeltaTime);
                citizen.Hunger = Math.Max(0f, citizen.Hunger - 5f * _context.DeltaTime);
                if (citizen.CurrentHealth < citizen.MaxHealth)
                {
                    citizen.CurrentHealth = Math.Min(citizen.MaxHealth, (int)(citizen.CurrentHealth + 5 * _context.DeltaTime));
                }
                return;
            }
            
            // Priority 3: Return to normal life after attack - but don't auto-assign work
            if (!isUnderAttack && citizen.IsInSafety)
            {
                citizen.IsInSafety = false;
                citizen.State = CitizenState.Idle; // Don't auto-assign work, wait for manual assignment
                DebugConsoleService.Log($"?? Citizen {citizen.Id} returning to normal life - waiting for job assignment");
            }
            
            // Priority 4: Handle manual work assignments (only when NOT under attack)
            if (!isUnderAttack && citizen.WorkPlace != BuildingType.None)
            {
                HandleManualWorkAssignment(citizen);
                return;
            }
            
            // Priority 5: Handle training at barracks (if manually assigned and not under attack)
            if (!isUnderAttack && citizen.State == CitizenState.Training)
            {
                HandleTraining(citizen);
                return;
            }
            
            // Priority 6: Basic needs when not working and not under attack
            if (!isUnderAttack)
            {
                if (citizen.Energy < 30f)
                {
                    citizen.State = CitizenState.Resting;
                    citizen.Energy = Math.Min(100f, citizen.Energy + 25f * _context.DeltaTime);
                    return;
                }
                
                if (citizen.Hunger > 70f && _context.ResourceManager.Food > 0)
                {
                    citizen.Hunger = Math.Max(0f, citizen.Hunger - 30f);
                    _context.ResourceManager.ConsumeResources(new Dictionary<ResourceType, int> { { ResourceType.Food, 1 } });
                    return;
                }
                
                // Priority 7: Wander around (only when not working and not under attack)
                if (citizen.CurrentPath.Count == 0 || citizen.State == CitizenState.Moving)
                {
                    WanderRandomly(citizen);
                }
            }
        }
        
        /// <summary>
        /// Handle citizens with manual work assignments
        /// </summary>
        private void HandleManualWorkAssignment(Citizen citizen)
        {
            // If citizen is assigned to barracks, handle training
            if (citizen.WorkPlace == BuildingType.Barracks)
            {
                var barracksPos = (citizen.WorkPlaceX, citizen.WorkPlaceY);
                
                // Check if at barracks and can start training
                if (Math.Abs(citizen.TileX - citizen.WorkPlaceX) <= 1 && Math.Abs(citizen.TileY - citizen.WorkPlaceY) <= 1)
                {
                    if (citizen.State != CitizenState.Training)
                    {
                        // Check if barracks has capacity
                        if (_barracksTrainees.TryGetValue(barracksPos, out var trainees) && trainees.Count < MaxTraineesPerBarracks)
                        {
                            StartTraining(citizen);
                            trainees.Add(citizen.Id);
                        }
                        else
                        {
                            // Barracks full, wait nearby
                            citizen.State = CitizenState.Idle;
                        }
                    }
                }
                else
                {
                    // Go to barracks
                    citizen.NavigateToPosition(citizen.WorkPlaceX, citizen.WorkPlaceY);
                    citizen.State = CitizenState.Moving;
                }
                return;
            }
            
            // Handle other work assignments (production buildings)
            if (citizen.State == CitizenState.Working)
            {
                HandleWorking(citizen);
                return;
            }
            
            // Go to work place if not there
            if (Math.Abs(citizen.TileX - citizen.WorkPlaceX) <= 1 && Math.Abs(citizen.TileY - citizen.WorkPlaceY) <= 1)
            {
                StartWorking(citizen);
            }
            else
            {
                citizen.NavigateToPosition(citizen.WorkPlaceX, citizen.WorkPlaceY);
                citizen.State = CitizenState.Moving;
            }
        }
        
        private void HandleTraining(Citizen citizen)
        {
            citizen.StateTimer += _context.DeltaTime;
            
            // Train for 30 seconds then become a soldier
            if (citizen.StateTimer >= TrainingDuration)
            {
                CompleteTraining(citizen);
                return;
            }
            
            // Consume energy while training
            citizen.Energy = Math.Max(0f, citizen.Energy - 1.5f * _context.DeltaTime);
            
            // Stop training if too tired
            if (citizen.Energy < 5f)
            {
                StopTraining(citizen);
                DebugConsoleService.Log($"?? Citizen {citizen.Id} too tired to continue training");
            }
        }
        
        private void CompleteTraining(Citizen citizen)
        {
            // Remove from barracks trainees
            var barracksPos = (citizen.WorkPlaceX, citizen.WorkPlaceY);
            if (_barracksTrainees.ContainsKey(barracksPos))
            {
                _barracksTrainees[barracksPos].Remove(citizen.Id);
            }
            
            // Transform into soldier
            citizen.BecomeaSoldier();
            citizen.State = CitizenState.Moving;
            citizen.StateTimer = 0f;
            
            DebugConsoleService.Log($"??? Citizen {citizen.Id} completed training and became a soldier!");
        }
        
        private void StopTraining(Citizen citizen)
        {
            // Remove from barracks trainees
            var barracksPos = (citizen.WorkPlaceX, citizen.WorkPlaceY);
            if (_barracksTrainees.ContainsKey(barracksPos))
            {
                _barracksTrainees[barracksPos].Remove(citizen.Id);
            }
            
            citizen.State = CitizenState.Resting;
            citizen.StateTimer = 0f;
        }
        
        private void HandleWorking(Citizen citizen)
        {
            // Work cycles: 20 seconds work, 5 seconds break, 10 seconds eat
            const float WorkDuration = 20f;
            const float BreakDuration = 5f;
            const float EatDuration = 10f;
            
            citizen.StateTimer += _context.DeltaTime;
            
            // Handle different work phases
            if (citizen.StateTimer < WorkDuration)
            {
                // Working phase
                citizen.State = CitizenState.Working;
                citizen.Energy = Math.Max(0f, citizen.Energy - 1.2f * _context.DeltaTime);
                citizen.Hunger = Math.Min(100f, citizen.Hunger + 1.5f * _context.DeltaTime);
                
                // Production happens during work (handled by JobAssignmentService)
            }
            else if (citizen.StateTimer < WorkDuration + BreakDuration)
            {
                // Break phase
                citizen.State = CitizenState.Resting;
                citizen.Energy = Math.Min(100f, citizen.Energy + 15f * _context.DeltaTime);
                
                if (citizen.StateTimer == WorkDuration + _context.DeltaTime) // First frame of break
                {
                    DebugConsoleService.Log($"?? Citizen {citizen.Id} taking a break from work");
                }
            }
            else if (citizen.StateTimer < WorkDuration + BreakDuration + EatDuration)
            {
                // Eating phase
                citizen.State = CitizenState.Idle; // Eating state
                citizen.Hunger = Math.Max(0f, citizen.Hunger - 20f * _context.DeltaTime);
                
                // Consume food if available
                if (citizen.StateTimer == WorkDuration + BreakDuration + _context.DeltaTime && _context.ResourceManager.Food > 0) // First frame of eating
                {
                    _context.ResourceManager.ConsumeResources(new Dictionary<ResourceType, int> { { ResourceType.Food, 1 } });
                    DebugConsoleService.Log($"?? Citizen {citizen.Id} eating food");
                }
            }
            else
            {
                // Reset cycle
                citizen.StateTimer = 0f;
                DebugConsoleService.Log($"?? Citizen {citizen.Id} starting new work cycle");
            }
            
            // Emergency stop if too tired or hungry
            if (citizen.Energy < 5f)
            {
                citizen.State = CitizenState.Resting;
                citizen.Energy = Math.Min(100f, citizen.Energy + 25f * _context.DeltaTime);
                DebugConsoleService.Log($"?? Citizen {citizen.Id} exhausted, forced rest");
            }
            
            if (citizen.Hunger > 90f && _context.ResourceManager.Food > 0)
            {
                citizen.Hunger = Math.Max(0f, citizen.Hunger - 40f);
                _context.ResourceManager.ConsumeResources(new Dictionary<ResourceType, int> { { ResourceType.Food, 1 } });
                DebugConsoleService.Log($"??? Citizen {citizen.Id} emergency eating");
            }
        }
        
        private void StartWorking(Citizen citizen)
        {
            citizen.State = CitizenState.Working;
            citizen.StateTimer = 0f;
            citizen.ProductionTimer = 0f;
            citizen.CurrentPath.Clear();
            DebugConsoleService.Log($"?? Citizen {citizen.Id} started working at {citizen.WorkPlace}");
        }
        
        private void StartTraining(Citizen citizen)
        {
            citizen.State = CitizenState.Training;
            citizen.StateTimer = 0f;
            citizen.CurrentPath.Clear();
            DebugConsoleService.Log($"?? Citizen {citizen.Id} started training at barracks");
        }
        
        private void UpdateSoldierAI(Citizen soldier, bool isUnderAttack)
        {
            // Priority 1: Fight enemies when under attack
            if (isUnderAttack)
            {
                var nearbyEnemies = _context.NearbyEnemies.Where(e => e.IsAlive).ToList();
                if (nearbyEnemies.Any())
                {
                    var closestEnemy = nearbyEnemies
                        .OrderBy(e => CalculateDistance(soldier.X, soldier.Y, e.X, e.Y))
                        .First();
                    
                    float distance = CalculateDistance(soldier.X, soldier.Y, closestEnemy.X, closestEnemy.Y);
                    float attackRange = soldier.AttackRange * _context.GameMap.TileSize;
                    
                    if (distance <= attackRange)
                    {
                        if (soldier.CanAttackEnemy())
                        {
                            soldier.AttackEnemy(closestEnemy);
                            soldier.State = CitizenState.Fighting;
                            return;
                        }
                    }
                    else
                    {
                        int enemyTileX = (int)(closestEnemy.X / _context.GameMap.TileSize);
                        int enemyTileY = (int)(closestEnemy.Y / _context.GameMap.TileSize);
                        soldier.NavigateToPosition(enemyTileX, enemyTileY);
                        soldier.State = CitizenState.Fighting;
                        return;
                    }
                }
                
                // No nearby enemies, look for civilians to protect
                var nearbyCivilians = _context.NearbyCitizens.Where(c => c.IsAlive && !c.IsSoldier).ToList();
                if (nearbyCivilians.Any())
                {
                    var civilianInDanger = nearbyCivilians.FirstOrDefault(c => !c.IsInSafety);
                    if (civilianInDanger != null)
                    {
                        soldier.NavigateToPosition(civilianInDanger.TileX, civilianInDanger.TileY);
                        soldier.State = CitizenState.Fighting;
                        DebugConsoleService.Log($"??? Soldier {soldier.Id} protecting civilian {civilianInDanger.Id}");
                        return;
                    }
                }
            }
            
            // Priority 2: Basic needs
            if (soldier.Energy < 20f)
            {
                soldier.State = CitizenState.Resting;
                soldier.Energy = Math.Min(100f, soldier.Energy + 30f * _context.DeltaTime);
                return;
            }
            
            if (soldier.Hunger > 80f && _context.ResourceManager.Food > 0)
            {
                soldier.Hunger = Math.Max(0f, soldier.Hunger - 40f);
                _context.ResourceManager.ConsumeResources(new Dictionary<ResourceType, int> { { ResourceType.Food, 1 } });
                return;
            }
            
            // Priority 3: Patrol the kingdom
            if (soldier.CurrentPath.Count == 0 || soldier.State != CitizenState.Moving)
            {
                PatrolRandomly(soldier);
            }
        }
        
        private void UpdateEnemyAI(Enemy enemy, float deltaTime)
        {
            _context.UpdateContext(enemy);
            _context.DeltaTime = deltaTime;
            
            if (!enemy.IsAlive) return;
            
            // Ensure enemy keeps moving and attacking - be more aggressive
            enemy.LastAttackTime += deltaTime;
            
            // Priority 1: Attack nearby citizens (civilians and soldiers)
            var nearbyTargets = _context.NearbyCitizens.Where(c => c.IsAlive && !c.IsInSafety).ToList();
            if (nearbyTargets.Any())
            {
                var target = nearbyTargets
                    .OrderBy(c => CalculateDistance(enemy.X, enemy.Y, c.X, c.Y))
                    .First();
                
                AttackOrMoveToTarget(enemy, target.X, target.Y, () => {
                    target.TakeDamage(enemy.Damage);
                    enemy.LastAttackTime = 0f;
                    enemy.State = EnemyState.Attacking;
                    DebugConsoleService.Log($"?? Enemy {enemy.Type} #{enemy.Id} attacked {(target.IsSoldier ? "Soldier" : "Civilian")} {target.Id} for {enemy.Damage} damage");
                });
                return;
            }
            
            // Priority 2: Destroy buildings aggressively
            var nearbyBuildings = _context.NearbyBuildings.ToList();
            if (nearbyBuildings.Any())
            {
                var target = SelectBestBuildingTarget(enemy, nearbyBuildings);
                if (target.HasValue)
                {
                    var building = target.Value;
                    float targetX = building.x * _context.GameMap.TileSize + _context.GameMap.TileSize / 2;
                    float targetY = building.y * _context.GameMap.TileSize + _context.GameMap.TileSize / 2;
                    
                    AttackOrMoveToTarget(enemy, targetX, targetY, () => {
                        enemy.LastAttackTime = 0f;
                        enemy.State = EnemyState.Attacking;
                        
                        // Destroy buildings with chance
                        if (ShouldDestroyBuilding(building.type))
                        {
                            _context.GameMap.Buildings[building.y, building.x] = BuildingType.None;
                            DebugConsoleService.Log($"?? {building.type} at ({building.x}, {building.y}) destroyed by {enemy.Type} #{enemy.Id}!");
                        }
                        else
                        {
                            DebugConsoleService.Log($"?? Enemy {enemy.Type} #{enemy.Id} damaged {building.type} at ({building.x}, {building.y})");
                        }
                    });
                    return;
                }
            }
            
            // Priority 3: Hunt for targets in larger area - be more persistent
            SeekTargetsInLargerArea(enemy);
        }
        
        private bool ShouldDestroyBuilding(BuildingType building)
        {
            return building switch
            {
                BuildingType.House => new Random().NextDouble() < 0.15,      // 15% chance - more destruction
                BuildingType.Farm => new Random().NextDouble() < 0.12,      // 12% chance
                BuildingType.LumberMill => new Random().NextDouble() < 0.10, // 10% chance
                BuildingType.CoalMine => new Random().NextDouble() < 0.10,  // 10% chance
                BuildingType.IronMine => new Random().NextDouble() < 0.10,  // 10% chance
                BuildingType.DefenseTower => new Random().NextDouble() < 0.08, // 8% chance (still harder to destroy)
                BuildingType.Barracks => new Random().NextDouble() < 0.08,  // 8% chance
                BuildingType.Wall => new Random().NextDouble() < 0.20,      // 20% chance (walls are easier to break)
                _ => new Random().NextDouble() < 0.08                       // 8% chance for other buildings
            };
        }
        
        private void AttackOrMoveToTarget(Enemy enemy, float targetX, float targetY, Action attackAction)
        {
            float distance = CalculateDistance(enemy.X, enemy.Y, targetX, targetY);
            float attackRange = enemy.AttackRange * _context.GameMap.TileSize;
            
            if (distance <= attackRange)
            {
                if (enemy.CanAttack)
                {
                    attackAction();
                }
            }
            else
            {
                int targetTileX = (int)(targetX / _context.GameMap.TileSize);
                int targetTileY = (int)(targetY / _context.GameMap.TileSize);
                
                enemy.Path = NavigationSystem.FindPath(enemy.TileX, enemy.TileY, targetTileX, targetTileY, false);
                enemy.PathIndex = 0;
                enemy.State = EnemyState.Moving;
            }
        }
        
        private (int x, int y, BuildingType type)? SelectBestBuildingTarget(Enemy enemy, List<(int x, int y, BuildingType type)> buildings)
        {
            // Priority targeting
            var priorityTargets = buildings.Where(b => GetBuildingPriority(b.type) <= 3).ToList();
            
            if (priorityTargets.Any())
            {
                return priorityTargets
                    .OrderBy(b => GetBuildingPriority(b.type))
                    .ThenBy(b => CalculateDistance(enemy.TileX, enemy.TileY, b.x, b.y))
                    .First();
            }
            
            return buildings
                .OrderBy(b => CalculateDistance(enemy.TileX, enemy.TileY, b.x, b.y))
                .FirstOrDefault();
        }
        
        private int GetBuildingPriority(BuildingType building)
        {
            return building switch
            {
                BuildingType.DefenseTower => 1,  // Highest priority - destroy defenses first
                BuildingType.Barracks => 2,      // Military buildings high priority
                BuildingType.LumberMill => 3,    // Production buildings
                BuildingType.CoalMine => 3,
                BuildingType.IronMine => 3,
                BuildingType.Farm => 4,          // Food production
                BuildingType.House => 5,         // Civilian buildings
                BuildingType.Wall => 6,          // Walls last
                _ => 7
            };
        }
        
        private void SeekTargetsInLargerArea(Enemy enemy)
        {
            int searchRadius = 20;
            var target = FindAnyTargetInArea(enemy, searchRadius);
            
            if (target.HasValue)
            {
                enemy.Path = NavigationSystem.FindPath(enemy.TileX, enemy.TileY, target.Value.x, target.Value.y, false);
                enemy.PathIndex = 0;
                enemy.State = EnemyState.Moving;
                DebugConsoleService.Log($"?? Enemy {enemy.Type} hunting target at ({target.Value.x}, {target.Value.y})");
            }
            else
            {
                // No targets found, move to center to find more
                int centerX = _context.GameMap.Width / 2;
                int centerY = _context.GameMap.Height / 2;
                
                enemy.Path = NavigationSystem.FindPath(enemy.TileX, enemy.TileY, centerX, centerY, false);
                enemy.PathIndex = 0;
                enemy.State = EnemyState.Moving;
            }
        }
        
        private (int x, int y)? FindAnyTargetInArea(Enemy enemy, int searchRadius)
        {
            // Look for citizens first
            var nearbyCitizen = _context.Citizens
                .Where(c => c.IsAlive)
                .Where(c => Math.Abs(c.TileX - enemy.TileX) <= searchRadius && Math.Abs(c.TileY - enemy.TileY) <= searchRadius)
                .OrderBy(c => CalculateDistance(enemy.TileX, enemy.TileY, c.TileX, c.TileY))
                .FirstOrDefault();
            
            if (nearbyCitizen != null)
                return (nearbyCitizen.TileX, nearbyCitizen.TileY);
            
            // Look for buildings
            int startX = Math.Max(0, enemy.TileX - searchRadius);
            int endX = Math.Min(_context.GameMap.Width - 1, enemy.TileX + searchRadius);
            int startY = Math.Max(0, enemy.TileY - searchRadius);
            int endY = Math.Min(_context.GameMap.Height - 1, enemy.TileY + searchRadius);
            
            var buildings = new List<(int x, int y, int priority)>();
            
            for (int y = startY; y <= endY; y++)
            {
                for (int x = startX; x <= endX; x++)
                {
                    var building = _context.GameMap.GetBuilding(x, y);
                    if (building != BuildingType.None)
                    {
                        buildings.Add((x, y, GetBuildingPriority(building)));
                    }
                }
            }
            
            if (buildings.Any())
            {
                var target = buildings
                    .OrderBy(b => b.priority)
                    .ThenBy(b => CalculateDistance(enemy.TileX, enemy.TileY, b.x, b.y))
                    .First();
                
                return (target.x, target.y);
            }
            
            return null;
        }
        
        private void PatrolRandomly(Citizen soldier)
        {
            var random = new Random();
            int targetX = Math.Clamp(soldier.TileX + random.Next(-10, 10), 1, _context.GameMap.Width - 2);
            int targetY = Math.Clamp(soldier.TileY + random.Next(-10, 10), 1, _context.GameMap.Height - 2);
            
            if (soldier.NavigateToPosition(targetX, targetY))
            {
                soldier.State = CitizenState.Moving;
            }
        }
        
        private void WanderRandomly(Citizen citizen)
        {
            var random = new Random();
            int targetX = Math.Clamp(citizen.TileX + random.Next(-5, 5), 1, _context.GameMap.Width - 2);
            int targetY = Math.Clamp(citizen.TileY + random.Next(-5, 5), 1, _context.GameMap.Height - 2);
            
            if (citizen.NavigateToPosition(targetX, targetY))
            {
                citizen.State = CitizenState.Moving;
            }
        }
        
        private float CalculateDistance(float x1, float y1, float x2, float y2)
        {
            return (float)Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1));
        }
        
        private float CalculateDistance(int x1, int y1, int x2, int y2)
        {
            return (float)Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1));
        }
        
        public void RemoveCitizenTree(int citizenId)
        {
            // Remove house assignment
            _citizenHouses.Remove(citizenId);
            
            // Remove from barracks trainees
            foreach (var traineeList in _barracksTrainees.Values)
            {
                traineeList.Remove(citizenId);
            }
        }
        
        public void RemoveEnemyTree(int enemyId)
        {
            // No specific cleanup needed for enemies
        }
        
        public void AssignNewHouse(int citizenId, int x, int y)
        {
            _citizenHouses[citizenId] = (x, y);
            DebugConsoleService.Log($"?? Citizen {citizenId} assigned to new house at ({x}, {y})");
        }
        
        public void NotifyNewBarracks(int x, int y)
        {
            _barracksTrainees[(x, y)] = new List<int>();
            DebugConsoleService.Log($"??? New barracks registered at ({x}, {y}) - ready for manual training assignment!");
        }
    }
}