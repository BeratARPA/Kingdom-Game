namespace WPFUI.Models
{
    public class WaveDefinition
    {
        public int WaveNumber { get; set; }
        public string Name { get; set; } = "";
        public float PreparationTime { get; set; } = 30f; // Hazırlık süresi
        public float SpawnInterval { get; set; } = 2f; // Düşmanlar arası süre
        public List<EnemySpawn> Enemies { get; set; } = new();
        public Dictionary<ResourceType, int> CompletionRewards { get; set; } = new();       
    }         
}
