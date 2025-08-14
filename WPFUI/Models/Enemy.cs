using WPFUI.Services;

namespace WPFUI.Models
{
    public class Enemy
    {
        public int Id { get; set; }
        public EnemyType Type { get; set; }
        public EnemyState State { get; set; } = EnemyState.Spawning;

        // Position
        public float X { get; set; }
        public float Y { get; set; }
        public int TileX => (int)(X / 32);
        public int TileY => (int)(Y / 32);

        // Movement

        public List<(int x, int y)> Path { get; set; } = new();
        public int PathIndex { get; set; } = 0;
        public float Speed { get; set; }

        // Combat Stats
        public int MaxHealth { get; set; }
        public int CurrentHealth { get; set; }
        public int Damage { get; set; }
        public int Armor { get; set; }
        public float AttackRange { get; set; }
        public float AttackCooldown { get; set; }
        public float LastAttackTime { get; set; }

        // Behavior
        public BuildingType PreferredTarget { get; set; } = BuildingType.None;

        // Timing
        public float StateTimer { get; set; }
        public float SpawnTimer { get; set; }

        // Movement helpers
        private int _stuckCounter = 0;

        // Rewards
        public Dictionary<ResourceType, int> DropRewards { get; set; } = new();

        // Target tracking      
        public bool IsAlive => State != EnemyState.Dead && State != EnemyState.Dying;
        public bool CanAttack => LastAttackTime >= AttackCooldown;

        public static Enemy CreateEnemy(EnemyType type, float spawnX, float spawnY)
        {
            var enemy = new Enemy
            {
                Type = type,
                X = spawnX,
                Y = spawnY,
                State = EnemyState.Spawning
            };

            // Type-specific stats - NO DROP REWARDS anymore
            switch (type)
            {
                case EnemyType.Soldier:
                    enemy.MaxHealth = 100;
                    enemy.Speed = 25f;
                    enemy.Damage = 15;
                    enemy.Armor = 5;
                    enemy.AttackRange = 1.5f;
                    enemy.AttackCooldown = 1.5f;
                    break;

                case EnemyType.Knight:
                    enemy.MaxHealth = 200;
                    enemy.Speed = 20f;
                    enemy.Damage = 25;
                    enemy.Armor = 15;
                    enemy.AttackRange = 1.5f;
                    enemy.AttackCooldown = 2f;
                    enemy.PreferredTarget = BuildingType.DefenseTower;
                    break;

                case EnemyType.Archer:
                    enemy.MaxHealth = 80;
                    enemy.Speed = 30f;
                    enemy.Damage = 20;
                    enemy.Armor = 2;
                    enemy.AttackRange = 4f;
                    enemy.AttackCooldown = 1f;
                    enemy.PreferredTarget = BuildingType.None;
                    break;

                case EnemyType.Cavalry:
                    enemy.MaxHealth = 150;
                    enemy.Speed = 45f;
                    enemy.Damage = 30;
                    enemy.Armor = 8;
                    enemy.AttackRange = 2f;
                    enemy.AttackCooldown = 1.2f;
                    enemy.PreferredTarget = BuildingType.Farm;
                    break;

                case EnemyType.Siege:
                    enemy.MaxHealth = 300;
                    enemy.Speed = 15f;
                    enemy.Damage = 50;
                    enemy.Armor = 20;
                    enemy.AttackRange = 3f;
                    enemy.AttackCooldown = 3f;
                    enemy.PreferredTarget = BuildingType.Wall;
                    break;

                case EnemyType.Assassin:
                    enemy.MaxHealth = 60;
                    enemy.Speed = 50f;
                    enemy.Damage = 40;
                    enemy.Armor = 0;
                    enemy.AttackRange = 1f;
                    enemy.AttackCooldown = 0.8f;
                    enemy.PreferredTarget = BuildingType.None;
                    break;

                case EnemyType.Giant:
                    enemy.MaxHealth = 500;
                    enemy.Speed = 12f;
                    enemy.Damage = 60;
                    enemy.Armor = 25;
                    enemy.AttackRange = 2.5f;
                    enemy.AttackCooldown = 2.5f;
                    enemy.PreferredTarget = BuildingType.DefenseTower;
                    break;

                case EnemyType.Boss:
                    enemy.MaxHealth = 1000;
                    enemy.Speed = 18f;
                    enemy.Damage = 80;
                    enemy.Armor = 30;
                    enemy.AttackRange = 3f;
                    enemy.AttackCooldown = 2f;
                    enemy.PreferredTarget = BuildingType.DefenseTower;
                    break;
            }

            enemy.CurrentHealth = enemy.MaxHealth;
            return enemy;
        }

        public void TakeDamage(int damage)
        {
            int actualDamage = Math.Max(1, damage - Armor);
            CurrentHealth -= actualDamage;

            DebugConsoleService.Log($"Enemy {Type} took {actualDamage} damage ({CurrentHealth}/{MaxHealth})");

            if (CurrentHealth <= 0)
            {
                Die();
            }
        }

        public void Die()
        {
            State = EnemyState.Dying;
            StateTimer = 0f;
            DebugConsoleService.Log($"Enemy {Type} is dying");
        }

        // 🎯 SIMPLIFIED UPDATE - Only handles basic movement and position updates
        public void Update(float deltaTime, GameMap gameMap)
        {
            // Update timers
            StateTimer += deltaTime;
            LastAttackTime += deltaTime;

            // Handle basic movement
            UpdateMovement(deltaTime, gameMap);
        }

        private void UpdateMovement(float deltaTime, GameMap gameMap)
        {
            if (State == EnemyState.Spawning)
            {
                SpawnTimer += deltaTime;
                if (SpawnTimer >= 1f)
                {
                    State = EnemyState.Moving;
                    DebugConsoleService.Log($"Enemy {Type} spawned at ({TileX}, {TileY})");
                }
                return;
            }

            if (Path.Count == 0 || PathIndex >= Path.Count)
            {
                return;
            }

            // Move towards current waypoint
            var target = Path[PathIndex];
            float targetPixelX = target.x * 32 + 16;
            float targetPixelY = target.y * 32 + 16;

            float dx = targetPixelX - X;
            float dy = targetPixelY - Y;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy);

            if (distance < 16f)
            {
                PathIndex++;
                _stuckCounter = 0;
            }
            else
            {
                float moveDistance = Speed * deltaTime;
                X += (dx / distance) * moveDistance;
                Y += (dy / distance) * moveDistance;

                // Keep within bounds
                X = Math.Clamp(X, 16f, gameMap.Width * 32 - 16f);
                Y = Math.Clamp(Y, 16f, gameMap.Height * 32 - 16f);

                // Stuck detection
                if (distance < 2f)
                {
                    _stuckCounter++;
                    if (_stuckCounter > 60)
                    {                       
                        Path.Clear();
                        _stuckCounter = 0;
                    }
                }
            }
        }
    }
}
