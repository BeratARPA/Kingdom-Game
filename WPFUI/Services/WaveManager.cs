using WPFUI.Models;

namespace WPFUI.Services
{
    public static class WaveManager
    {
        public static List<WaveDefinition> GenerateWaves()
        {
            var waves = new List<WaveDefinition>();

            // Wave 1 - Tutorial (Easy start) - Better rewards
            waves.Add(new WaveDefinition
            {
                WaveNumber = 1,
                Name = "İlk Saldırı",
                PreparationTime = 30f,
                SpawnInterval = 3f,
                Enemies = new()
                {
                    new() { Type = EnemyType.Soldier, Count = 3, SpawnSide = SpawnSide.North },
                    new() { Type = EnemyType.Soldier, Count = 2, SpawnSide = SpawnSide.East, DelayAfterPrevious = 5f }
                },
                CompletionRewards = new() { { ResourceType.Wood, 100 }, { ResourceType.Food, 60 }, { ResourceType.Iron, 30 } }
            });

            // Wave 2 - Mixed Attack - Improved rewards
            waves.Add(new WaveDefinition
            {
                WaveNumber = 2,
                Name = "Karma Saldırı",
                PreparationTime = 45f,
                SpawnInterval = 2.5f,
                Enemies = new()
                {
                    new() { Type = EnemyType.Soldier, Count = 4, SpawnSide = SpawnSide.North },
                    new() { Type = EnemyType.Archer, Count = 2, SpawnSide = SpawnSide.South, DelayAfterPrevious = 3f },
                    new() { Type = EnemyType.Soldier, Count = 3, SpawnSide = SpawnSide.West, DelayAfterPrevious = 2f }
                },
                CompletionRewards = new() { { ResourceType.Iron, 80 }, { ResourceType.Coal, 50 }, { ResourceType.Wood, 60 } }
            });

            // Wave 3 - Knight Attack - Significant rewards
            waves.Add(new WaveDefinition
            {
                WaveNumber = 3,
                Name = "Şövalye Saldırısı",
                PreparationTime = 60f,
                SpawnInterval = 2f,
                Enemies = new()
                {
                    new() { Type = EnemyType.Knight, Count = 2, SpawnSide = SpawnSide.North },
                    new() { Type = EnemyType.Soldier, Count = 6, SpawnSide = SpawnSide.Random, DelayAfterPrevious = 2f },
                    new() { Type = EnemyType.Archer, Count = 3, SpawnSide = SpawnSide.Random, DelayAfterPrevious = 1f }
                },
                CompletionRewards = new() { { ResourceType.Iron, 120 }, { ResourceType.Wood, 100 }, { ResourceType.Coal, 60 } }
            });

            // Wave 4 - Fast Attack - Good rewards
            waves.Add(new WaveDefinition
            {
                WaveNumber = 4,
                Name = "Hızlı Saldırı",
                PreparationTime = 75f,
                SpawnInterval = 1.5f,
                Enemies = new()
                {
                    new() { Type = EnemyType.Cavalry, Count = 3, SpawnSide = SpawnSide.Random },
                    new() { Type = EnemyType.Assassin, Count = 4, SpawnSide = SpawnSide.Random, DelayAfterPrevious = 2f },
                    new() { Type = EnemyType.Knight, Count = 2, SpawnSide = SpawnSide.Random, DelayAfterPrevious = 3f }
                },
                CompletionRewards = new() { { ResourceType.Food, 150 }, { ResourceType.Coal, 80 }, { ResourceType.Iron, 70 } }
            });

            // Wave 5 - Siege - Major rewards
            waves.Add(new WaveDefinition
            {
                WaveNumber = 5,
                Name = "Kuşatma Saldırısı",
                PreparationTime = 90f,
                SpawnInterval = 2.5f,
                Enemies = new()
                {
                    new() { Type = EnemyType.Siege, Count = 2, SpawnSide = SpawnSide.North },
                    new() { Type = EnemyType.Knight, Count = 4, SpawnSide = SpawnSide.Random, DelayAfterPrevious = 5f },
                    new() { Type = EnemyType.Soldier, Count = 8, SpawnSide = SpawnSide.Random, DelayAfterPrevious = 2f }
                },
                CompletionRewards = new() { { ResourceType.Iron, 200 }, { ResourceType.Wood, 160 }, { ResourceType.Coal, 100 } }
            });

            // Generate progressive waves 6-9
            for (int i = 6; i <= 9; i++)
            {
                waves.Add(GenerateProgressiveWave(i));
            }

            // Wave 10 - Boss Fight - Massive rewards!
            waves.Add(new WaveDefinition
            {
                WaveNumber = 10,
                Name = "Boss Saldırısı",
                PreparationTime = 120f,
                SpawnInterval = 3f,
                Enemies = new()
                {
                    new() { Type = EnemyType.Boss, Count = 1, SpawnSide = SpawnSide.North },
                    new() { Type = EnemyType.Giant, Count = 2, SpawnSide = SpawnSide.Random, DelayAfterPrevious = 10f },
                    new() { Type = EnemyType.Knight, Count = 6, SpawnSide = SpawnSide.Random, DelayAfterPrevious = 5f },
                    new() { Type = EnemyType.Siege, Count = 1, SpawnSide = SpawnSide.Random, DelayAfterPrevious = 8f }
                },
                CompletionRewards = new() {
                    { ResourceType.Iron, 500 },
                    { ResourceType.Wood, 400 },
                    { ResourceType.Coal, 300 },
                    { ResourceType.Food, 350 }
                }
            });

            return waves;
        }

        private static WaveDefinition GenerateProgressiveWave(int waveNumber)
        {
            var difficulty = waveNumber * 0.5f;

            var enemies = new List<EnemySpawn>
            {
                new() { Type = EnemyType.Soldier, Count = (int)(4 + difficulty * 2), SpawnSide = SpawnSide.Random },
                new() { Type = EnemyType.Knight, Count = (int)(1 + difficulty), SpawnSide = SpawnSide.Random, DelayAfterPrevious = 3f },
                new() { Type = EnemyType.Archer, Count = (int)(2 + difficulty), SpawnSide = SpawnSide.Random, DelayAfterPrevious = 2f },
                new() { Type = EnemyType.Cavalry, Count = (int)(1 + difficulty * 0.5f), SpawnSide = SpawnSide.Random, DelayAfterPrevious = 4f }
            };

            // Add stronger enemies in later waves
            if (waveNumber >= 7)
            {
                enemies.Add(new EnemySpawn { Type = EnemyType.Siege, Count = 1, SpawnSide = SpawnSide.Random, DelayAfterPrevious = 6f });
            }

            if (waveNumber >= 8)
            {
                enemies.Add(new EnemySpawn { Type = EnemyType.Giant, Count = 1, SpawnSide = SpawnSide.Random, DelayAfterPrevious = 8f });
            }

            // 🎯 MUCH BETTER REWARDS - Progressive scaling
            int baseIron = (int)(60 + difficulty * 25);
            int baseWood = (int)(80 + difficulty * 20);
            int baseCoal = (int)(40 + difficulty * 15);
            int baseFood = (int)(50 + difficulty * 18);

            return new WaveDefinition
            {
                WaveNumber = waveNumber,
                Name = $"Dalga {waveNumber}",
                PreparationTime = Math.Min(120f, 45f + waveNumber * 5f),
                SpawnInterval = Math.Max(1f, 3f - waveNumber * 0.1f),
                Enemies = enemies,
                CompletionRewards = new() {
                    { ResourceType.Iron, baseIron },
                    { ResourceType.Wood, baseWood },
                    { ResourceType.Coal, baseCoal },
                    { ResourceType.Food, baseFood }
                }
            };
        }
    }
}
