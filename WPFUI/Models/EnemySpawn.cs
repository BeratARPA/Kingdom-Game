namespace WPFUI.Models
{
    public class EnemySpawn
    {
        public EnemyType Type { get; set; }
        public int Count { get; set; }
        public SpawnSide SpawnSide { get; set; } = SpawnSide.Random;
        public float DelayAfterPrevious { get; set; } = 0f;
    }
}
