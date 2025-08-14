using WPFUI.Services;

namespace WPFUI.Models
{
    public class Citizen
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public int TileX { get; set; }
        public int TileY { get; set; }

        // Health System
        public int MaxHealth { get; set; } = 100;
        public int CurrentHealth { get; set; } = 100;
        public bool IsAlive => CurrentHealth > 0 && State != CitizenState.Dead;

        // Simple navigation 
        public List<(int x, int y)> CurrentPath { get; set; } = new();
        public int CurrentPathIndex { get; set; } = 0;
        public float BaseSpeed { get; set; } = 30f;
        public float Speed => CalculateActualSpeed();

        // State
        public CitizenState State { get; set; } = CitizenState.Moving;
        public BuildingType WorkPlace { get; set; } = BuildingType.None;
        public int WorkPlaceX { get; set; } = -1;
        public int WorkPlaceY { get; set; } = -1;

        // Safety system
        public bool IsInSafety { get; set; } = false;
        public int SafetyBuildingX { get; set; } = -1;
        public int SafetyBuildingY { get; set; } = -1;

        // Timing - These are now managed by AI
        public float StateTimer { get; set; }
        public float HungerTimer { get; set; } = 0f;
        public float ProductionTimer { get; set; } = 0f;

        // Stats
        public float Hunger { get; set; } = 0f;
        public float Energy { get; set; } = 100f;

        // Combat stats (for soldiers)
        public bool IsSoldier { get; set; } = false;
        public int Damage { get; set; } = 20;
        public float AttackRange { get; set; } = 1.5f;
        public float AttackCooldown { get; set; } = 1.0f;
        public float LastAttackTime { get; set; } = 0f;

        // Movement helpers
        private int _stuckCounter = 0;
        private int MapHeight { get; set; }
        private int MapWidth { get; set; }
        private int TileSize { get; set; }

        private float CalculateActualSpeed()
        {
            float speedMultiplier = 1.0f;
            if (Hunger > 60f) speedMultiplier *= 0.8f;
            if (Energy < 20f) speedMultiplier *= 0.6f;
            if (CurrentHealth < MaxHealth * 0.5f) speedMultiplier *= 0.7f;
            return BaseSpeed * Math.Max(0.3f, speedMultiplier);
        }

        public void TakeDamage(int damage)
        {
            if (!IsAlive) return;

            CurrentHealth = Math.Max(0, CurrentHealth - damage);
            DebugConsoleService.Log($"Citizen {Id} took {damage} damage ({CurrentHealth}/{MaxHealth})");

            if (CurrentHealth <= 0)
            {
                Die();
            }
        }

        public void Die()
        {
            State = CitizenState.Dead;
            CurrentPath.Clear();
            DebugConsoleService.Log($"Citizen {Id} died");
        }

        public void BecomeaSoldier()
        {
            IsSoldier = true;
            MaxHealth = 150;
            CurrentHealth = MaxHealth;
            BaseSpeed = 35f;
            WorkPlace = BuildingType.None;
            WorkPlaceX = -1;
            WorkPlaceY = -1;
            State = CitizenState.Moving;
            DebugConsoleService.Log($"Citizen {Id} became a soldier");
        }

        public void AssignWork(BuildingType building, int buildingX, int buildingY)
        {
            if (IsSoldier) return; // Soldiers don't work

            WorkPlace = building;
            WorkPlaceX = buildingX;
            WorkPlaceY = buildingY;
        }

        // 🎯 SIMPLIFIED UPDATE - Only handles basic movement and position updates
        public void Update(float deltaTime, int mapWidth, int mapHeight, int tileSize)
        {
            if (!IsAlive) return;

            MapWidth = mapWidth;
            MapHeight = mapHeight;
            TileSize = tileSize;

            // Update timers
            StateTimer += deltaTime;
            HungerTimer += deltaTime;
            ProductionTimer += deltaTime;
            LastAttackTime += deltaTime;

            // Update position and handle movement
            UpdatePosition();
            UpdateMovement(deltaTime);
        }

        private void UpdatePosition()
        {
            TileX = Math.Clamp((int)(X / TileSize), 0, MapWidth - 1);
            TileY = Math.Clamp((int)(Y / TileSize), 0, MapHeight - 1);

            // Check if arrived at safety building
            if (State == CitizenState.Fleeing && SafetyBuildingX >= 0 && SafetyBuildingY >= 0)
            {
                if (Math.Abs(TileX - SafetyBuildingX) <= 1 && Math.Abs(TileY - SafetyBuildingY) <= 1)
                {
                    EnterSafety();
                }
            }
        }

        private void UpdateMovement(float deltaTime)
        {
            if (CurrentPath.Count == 0 || CurrentPathIndex >= CurrentPath.Count)
            {
                return;
            }

            // Move towards current waypoint
            var targetWaypoint = CurrentPath[CurrentPathIndex];
            float waypointX = targetWaypoint.x * TileSize + TileSize / 2;
            float waypointY = targetWaypoint.y * TileSize + TileSize / 2;

            float dx = waypointX - X;
            float dy = waypointY - Y;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy);

            if (distance < TileSize * 0.4f)
            {
                CurrentPathIndex++;
                _stuckCounter = 0;
            }
            else
            {
                float currentSpeed = Speed;
                X += (dx / distance) * currentSpeed * deltaTime;
                Y += (dy / distance) * currentSpeed * deltaTime;

                X = Math.Clamp(X, TileSize * 0.5f, (MapWidth - 0.5f) * TileSize);
                Y = Math.Clamp(Y, TileSize * 0.5f, (MapHeight - 0.5f) * TileSize);

                if (distance < 2f)
                {
                    _stuckCounter++;
                    if (_stuckCounter > 100)
                    {                        
                        CurrentPath.Clear();
                        _stuckCounter = 0;
                    }
                }
            }
        }

        private void EnterSafety()
        {
            State = CitizenState.InSafety;
            IsInSafety = true;
            CurrentPath.Clear();
            DebugConsoleService.Log($"Citizen {Id} entered safety");
        }

        public void ExitSafety()
        {
            if (State == CitizenState.InSafety)
            {
                State = CitizenState.Moving;
                IsInSafety = false;
                SafetyBuildingX = -1;
                SafetyBuildingY = -1;
                DebugConsoleService.Log($"Citizen {Id} exited safety");
            }
        }

        public bool CanAttackEnemy()
        {
            return IsSoldier && IsAlive && LastAttackTime >= AttackCooldown;
        }

        public void AttackEnemy(Enemy enemy)
        {
            if (!CanAttackEnemy()) return;

            enemy.TakeDamage(Damage);
            LastAttackTime = 0f;
            DebugConsoleService.Log($"Soldier {Id} attacked enemy {enemy.Type} for {Damage} damage");
        }

        public bool NavigateToPosition(int targetX, int targetY)
        {
            var path = NavigationSystem.FindPath(TileX, TileY, targetX, targetY, false);

            if (path.Count > 0)
            {
                CurrentPath = path;
                CurrentPathIndex = 0;
                if (State != CitizenState.Fleeing) State = CitizenState.Moving;
                StateTimer = 0;
                _stuckCounter = 0;
                return true;
            }

            return false;
        }      
    }
}
