using WPFUI.Services;

namespace WPFUI.Models
{
    public abstract class DefenseTower
    {
        public int X { get; set; }
        public int Y { get; set; }
        public float Range { get; protected set; }
        public int Damage { get; protected set; }
        public float AttackSpeed { get; protected set; } // Attacks per second
        public float LastAttackTime { get; set; }
        public Enemy? CurrentTarget { get; set; }

        protected DefenseTower(int x, int y)
        {
            X = x;
            Y = y;
        }

        public virtual void Update(float deltaTime, List<Enemy> enemies)
        {
            LastAttackTime += deltaTime;

            // Find target if we don't have one or current target is dead/out of range
            if (CurrentTarget == null || !CurrentTarget.IsAlive || !IsInRange(CurrentTarget))
            {
                CurrentTarget = FindBestTarget(enemies);
            }

            // Attack if we have a target and can attack
            if (CurrentTarget != null && CanAttack())
            {
                Attack(CurrentTarget);
                LastAttackTime = 0f;

                // Create visual effect
                CreateAttackEffect(CurrentTarget);
            }
        }

        protected virtual Enemy? FindBestTarget(List<Enemy> enemies)
        {
            Enemy? bestTarget = null;
            float closestDistance = float.MaxValue;

            foreach (var enemy in enemies)
            {
                if (!enemy.IsAlive || enemy.State == EnemyState.Dead || enemy.State == EnemyState.Dying) 
                    continue;

                float distance = GetDistance(enemy);
                if (distance <= Range && distance < closestDistance)
                {
                    closestDistance = distance;
                    bestTarget = enemy;
                }
            }

            return bestTarget;
        }

        protected float GetDistance(Enemy enemy)
        {
            float towerCenterX = X * 32 + 16;
            float towerCenterY = Y * 32 + 16;
            float dx = enemy.X - towerCenterX;
            float dy = enemy.Y - towerCenterY;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        protected bool IsInRange(Enemy enemy)
        {
            return GetDistance(enemy) <= Range;
        }

        protected bool CanAttack()
        {
            return LastAttackTime >= (1f / AttackSpeed);
        }

        protected virtual void CreateAttackEffect(Enemy target)
        {
            DebugConsoleService.Log($"🏹 {GetType().Name} at ({X}, {Y}) fired at {target.Type} #{target.Id} - Distance: {GetDistance(target):F1}");
        }

        protected abstract void Attack(Enemy target);
    }
}
