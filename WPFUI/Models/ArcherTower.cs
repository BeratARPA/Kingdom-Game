using WPFUI.Services;

namespace WPFUI.Models
{
    public class ArcherTower : DefenseTower
    {
        public ArcherTower(int x, int y) : base(x, y)
        {
            Range = 128f; // Increased range for better coverage
            Damage = 25; // Increased damage to actually kill enemies
            AttackSpeed = 1.5f; // 1.5 attacks per second
        }

        protected override void Attack(Enemy target)
        {
            if (target != null && target.IsAlive)
            {
                target.TakeDamage(Damage);
            }
        }
    }
}
