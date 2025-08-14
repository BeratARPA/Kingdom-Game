using SkiaSharp;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WPFUI.Models;

namespace WPFUI.Services
{
    public static class SkiaMapRendererService
    {
        private static readonly Dictionary<TileType, SKColor> TileColors = new()
        {
            { TileType.Grass, new SKColor(85, 170, 85) },      // More realistic green
            { TileType.Forest, new SKColor(34, 100, 34) },     // Darker forest green
            { TileType.Water, new SKColor(30, 100, 200) },     // Deeper blue water
            { TileType.Stone, new SKColor(150, 150, 150) },    // Lighter stone
            { TileType.Coal, new SKColor(40, 40, 40) },        // Darker coal
            { TileType.IronOre, new SKColor(120, 80, 50) },    // More realistic iron ore color
        };

        private static readonly Dictionary<BuildingType, SKColor> BuildingColors = new()
        {
            // Resource Production Buildings
            { BuildingType.Farm, new SKColor(200, 180, 60) },           // Golden yellow
            { BuildingType.LumberMill, new SKColor(139, 90, 40) },      // Woody brown
            { BuildingType.CoalMine, new SKColor(50, 50, 50) },         // Dark gray
            { BuildingType.IronMine, new SKColor(120, 80, 50) },        // Iron ore color
            
            // Residential
            { BuildingType.House, new SKColor(160, 100, 50) },          // Warm brown
            
            // Military
            { BuildingType.Barracks, new SKColor(120, 60, 40) },        // Military reddish-brown
            
            // Defense Buildings
            { BuildingType.Wall, new SKColor(120, 120, 120) },          // Stone gray
            { BuildingType.DefenseTower, new SKColor(80, 120, 80) },    // Forest green
        };

        public static WriteableBitmap RenderWithBuildingsAndEnemies(GameMap map, List<Citizen> citizens, List<Enemy> enemies, int tileSize)
        {
            if (map == null) return CreateEmptyBitmap(800, 600);

            int width = map.Width * tileSize;
            int height = map.Height * tileSize;

            // Create SKImageInfo
            var imageInfo = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);

            // Create surface
            using var surface = SKSurface.Create(imageInfo);
            if (surface?.Canvas == null) return CreateEmptyBitmap(width, height);

            var canvas = surface.Canvas;
            canvas.Clear(SKColors.Green);

            // Draw layers
            DrawTilesAndBuildings(canvas, map, tileSize);
            DrawEnemySpawnZones(canvas, map, tileSize);  // Add spawn zone indicators
            DrawCitizens(canvas, citizens);
            DrawEnemies(canvas, enemies);
            DrawCombatEffects(canvas, citizens, enemies);
            DrawDefenseEffects(canvas, map, enemies, tileSize);

            // Convert to WriteableBitmap
            return ConvertToWriteableBitmap(surface, imageInfo);
        }

        private static void DrawEnemySpawnZones(SKCanvas canvas, GameMap map, int tileSize)
        {
            using var spawnPaint = new SKPaint
            {
                Color = new SKColor(255, 0, 0, 60), // Semi-transparent red
                Style = SKPaintStyle.Fill,
                IsAntialias = true
            };

            using var borderPaint = new SKPaint
            {
                Color = new SKColor(255, 0, 0, 120), // More opaque red border
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 2,
                IsAntialias = true
            };

            float mapWidth = map.Width * tileSize;
            float mapHeight = map.Height * tileSize;
            float spawnZoneSize = tileSize * 3; // 3 tile spawn zone

            // North spawn zone
            var northRect = new SKRect(0, 0, mapWidth, spawnZoneSize);
            canvas.DrawRect(northRect, spawnPaint);
            canvas.DrawRect(northRect, borderPaint);

            // South spawn zone  
            var southRect = new SKRect(0, mapHeight - spawnZoneSize, mapWidth, mapHeight);
            canvas.DrawRect(southRect, spawnPaint);
            canvas.DrawRect(southRect, borderPaint);

            // East spawn zone
            var eastRect = new SKRect(mapWidth - spawnZoneSize, 0, mapWidth, mapHeight);
            canvas.DrawRect(eastRect, spawnPaint);
            canvas.DrawRect(eastRect, borderPaint);

            // West spawn zone
            var westRect = new SKRect(0, 0, spawnZoneSize, mapHeight);
            canvas.DrawRect(westRect, spawnPaint);
            canvas.DrawRect(westRect, borderPaint);

            // Add spawn labels
            using var textPaint = new SKPaint
            {
                Color = SKColors.White,
                TextSize = 16,
                IsAntialias = true,
                Typeface = SKTypeface.Default,
                TextAlign = SKTextAlign.Center
            };

            canvas.DrawText("ENEMY SPAWN", mapWidth / 2, 20, textPaint);
            canvas.DrawText("ENEMY SPAWN", mapWidth / 2, mapHeight - 10, textPaint);
            
            canvas.Save();
            canvas.RotateDegrees(90, mapWidth - 15, mapHeight / 2);
            canvas.DrawText("ENEMY SPAWN", mapWidth - 15, mapHeight / 2, textPaint);
            canvas.Restore();

            canvas.Save();
            canvas.RotateDegrees(-90, 15, mapHeight / 2);
            canvas.DrawText("ENEMY SPAWN", 15, mapHeight / 2, textPaint);
            canvas.Restore();
        }

        private static void DrawTilesAndBuildings(SKCanvas canvas, GameMap map, int tileSize)
        {
            using var tilePaint = new SKPaint { IsAntialias = false };
            using var buildingPaint = new SKPaint { IsAntialias = false };

            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    var rect = new SKRect(x * tileSize, y * tileSize, (x + 1) * tileSize, (y + 1) * tileSize);

                    // Draw tile
                    var tileType = map.GetTile(x, y);
                    tilePaint.Color = TileColors.GetValueOrDefault(tileType, SKColors.Green);
                    canvas.DrawRect(rect, tilePaint);

                    // Draw building if exists
                    var buildingType = map.GetBuilding(x, y);
                    if (buildingType != BuildingType.None)
                    {
                        buildingPaint.Color = BuildingColors.GetValueOrDefault(buildingType, SKColors.Gray);
                        canvas.DrawRect(rect, buildingPaint);

                        // Add building border
                        using var borderPaint = new SKPaint
                        {
                            Style = SKPaintStyle.Stroke,
                            StrokeWidth = 1,
                            Color = SKColors.Black,
                            IsAntialias = true
                        };
                        canvas.DrawRect(rect, borderPaint);
                    }
                }
            }
        }

        private static void DrawCitizens(SKCanvas canvas, List<Citizen> citizens)
        {
            using var citizenPaint = new SKPaint { IsAntialias = true };
            using var textPaint = new SKPaint
            {
                Color = SKColors.White,
                TextSize = 8,
                IsAntialias = true,
                Typeface = SKTypeface.Default
            };

            foreach (var citizen in citizens.Where(c => c.IsAlive))
            {
                float x = citizen.X;
                float y = citizen.Y;
                float radius = citizen.IsSoldier ? 4f : 3f;

                // Citizen color based on state and type
                citizenPaint.Color = GetCitizenColor(citizen);
                canvas.DrawCircle(x, y, radius, citizenPaint);

                // Soldier indicator (larger circle)
                if (citizen.IsSoldier)
                {
                    using var soldierBorderPaint = new SKPaint
                    {
                        Style = SKPaintStyle.Stroke,
                        StrokeWidth = 1,
                        Color = SKColors.Yellow,
                        IsAntialias = true
                    };
                    canvas.DrawCircle(x, y, radius + 1, soldierBorderPaint);
                }

                // Health bar (always show for soldiers, show for others when damaged)
                if (citizen.IsSoldier || citizen.CurrentHealth < citizen.MaxHealth)
                {
                    DrawHealthBar(canvas, x, y - 8, citizen.CurrentHealth, citizen.MaxHealth, 12);
                }

                // State indicator
                DrawStateIndicator(canvas, citizen, x, y - 14);
            }
        }

        private static void DrawEnemies(SKCanvas canvas, List<Enemy> enemies)
        {
            using var enemyPaint = new SKPaint { IsAntialias = true };

            foreach (var enemy in enemies.Where(e => e.IsAlive))
            {
                float x = enemy.X;
                float y = enemy.Y;
                float radius = GetEnemySize(enemy.Type);

                // Enemy color
                enemyPaint.Color = GetEnemyColor(enemy);
                canvas.DrawCircle(x, y, radius, enemyPaint);

                // Enemy border
                using var borderPaint = new SKPaint
                {
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 1,
                    Color = SKColors.Black,
                    IsAntialias = true
                };
                canvas.DrawCircle(x, y, radius, borderPaint);

                // Health bar
                DrawHealthBar(canvas, x, y - radius - 6, enemy.CurrentHealth, enemy.MaxHealth, 16);

                // Attack indicator
                if (enemy.State == EnemyState.Attacking)
                {
                    DrawAttackEffect(canvas, x, y, radius + 3);
                }
            }
        }

        private static void DrawCombatEffects(SKCanvas canvas, List<Citizen> citizens, List<Enemy> enemies)
        {
            var soldiers = citizens.Where(c => c.IsSoldier && c.State == CitizenState.Fighting).ToList();

            using var linePaint = new SKPaint
            {
                Color = new SKColor(255, 0, 0, 128), // Semi-transparent red
                StrokeWidth = 2,
                Style = SKPaintStyle.Stroke,
                IsAntialias = true
            };

            foreach (var soldier in soldiers)
            {
                var nearbyEnemies = enemies.Where(e => e.IsAlive &&
                    Math.Abs(e.X - soldier.X) < 64 && Math.Abs(e.Y - soldier.Y) < 64).ToList();

                foreach (var enemy in nearbyEnemies)
                {
                    canvas.DrawLine(soldier.X, soldier.Y, enemy.X, enemy.Y, linePaint);
                }
            }
        }

        private static void DrawDefenseEffects(SKCanvas canvas, GameMap map, List<Enemy> enemies, int tileSize)
        {
            using var rangePaint = new SKPaint
            {
                Color = new SKColor(0, 255, 0, 32), // Very transparent green
                Style = SKPaintStyle.Fill,
                IsAntialias = true
            };

            using var attackPaint = new SKPaint
            {
                Color = new SKColor(255, 255, 0, 180), // Semi-transparent yellow
                StrokeWidth = 3,
                Style = SKPaintStyle.Stroke,
                IsAntialias = true
            };

            // Draw defense tower ranges and attacks
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    var building = map.GetBuilding(x, y);
                    float centerX = x * tileSize + tileSize / 2f;
                    float centerY = y * tileSize + tileSize / 2f;

                    if (building == BuildingType.DefenseTower)
                    {
                        DrawTowerEffect(canvas, centerX, centerY, 96f, enemies, rangePaint, attackPaint);
                    }
                }
            }
        }

        private static void DrawTowerEffect(SKCanvas canvas, float x, float y, float range, List<Enemy> enemies, SKPaint rangePaint, SKPaint attackPaint)
        {
            // Draw range circle (optional, comment out if too cluttered)
            // canvas.DrawCircle(x, y, range, rangePaint);

            // Draw attack lines to enemies in range
            var enemiesInRange = enemies.Where(e => e.IsAlive &&
                Math.Sqrt((e.X - x) * (e.X - x) + (e.Y - y) * (e.Y - y)) <= range).ToList();

            if (enemiesInRange.Any())
            {
                var closestEnemy = enemiesInRange.OrderBy(e =>
                    (e.X - x) * (e.X - x) + (e.Y - y) * (e.Y - y)).First();

                canvas.DrawLine(x, y, closestEnemy.X, closestEnemy.Y, attackPaint);
            }
        }

        private static void DrawHealthBar(SKCanvas canvas, float x, float y, int currentHealth, int maxHealth, float width)
        {
            if (maxHealth <= 0) return;

            float healthRatio = Math.Clamp((float)currentHealth / maxHealth, 0f, 1f);
            float height = 3f;

            using var bgPaint = new SKPaint { Color = SKColors.Black };
            using var healthPaint = new SKPaint { Color = SKColors.Green };
            using var damagePaint = new SKPaint { Color = SKColors.Red };

            float startX = x - width / 2;

            // Background
            canvas.DrawRect(startX, y, width, height, bgPaint);

            // Health portion
            if (healthRatio > 0)
            {
                canvas.DrawRect(startX, y, width * healthRatio, height, healthPaint);
            }

            // Damage portion
            if (healthRatio < 1)
            {
                canvas.DrawRect(startX + width * healthRatio, y, width * (1 - healthRatio), height, damagePaint);
            }
        }

        private static void DrawStateIndicator(SKCanvas canvas, Citizen citizen, float x, float y)
        {
            var indicatorColor = citizen.State switch
            {
                CitizenState.Working => SKColors.Green,
                CitizenState.Training => SKColors.Orange,               // Orange for training
                CitizenState.Fighting => SKColors.Red,
                CitizenState.Fleeing => SKColors.Yellow,
                CitizenState.InSafety => SKColors.Blue,
                CitizenState.Resting => SKColors.Purple,
                _ => SKColors.Transparent
            };

            if (indicatorColor == SKColors.Transparent) return;

            using var indicatorPaint = new SKPaint { Color = indicatorColor };
            canvas.DrawRect(x - 2, y, 4, 2, indicatorPaint);
        }

        private static void DrawAttackEffect(SKCanvas canvas, float x, float y, float radius)
        {
            using var flashPaint = new SKPaint
            {
                Color = new SKColor(255, 255, 0, 128), // Semi-transparent yellow
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 2,
                IsAntialias = true
            };

            canvas.DrawCircle(x, y, radius, flashPaint);
        }

        private static SKColor GetCitizenColor(Citizen citizen)
        {
            if (citizen.IsSoldier)
            {
                return citizen.State switch
                {
                    CitizenState.Fighting => SKColors.Red,
                    CitizenState.InSafety => SKColors.Blue,
                    _ => SKColors.DarkRed
                };
            }

            return citizen.State switch
            {
                CitizenState.Working => SKColors.Green,
                CitizenState.Training => SKColors.Orange,               // Orange for training
                CitizenState.Resting => SKColors.Yellow,
                CitizenState.Fleeing => SKColors.Orange,
                CitizenState.InSafety => SKColors.LightBlue,
                CitizenState.Dead => SKColors.Gray,
                _ => SKColors.White
            };
        }

        private static SKColor GetEnemyColor(Enemy enemy)
        {
            return enemy.Type switch
            {
                EnemyType.Soldier => SKColors.DarkRed,
                EnemyType.Knight => SKColors.DarkBlue,
                EnemyType.Archer => SKColors.DarkGreen,
                EnemyType.Cavalry => SKColors.Brown,
                EnemyType.Siege => SKColors.Gray,
                EnemyType.Assassin => SKColors.Black,
                EnemyType.Giant => SKColors.Purple,
                EnemyType.Boss => SKColors.Crimson,
                _ => SKColors.Red
            };
        }

        private static float GetEnemySize(EnemyType type)
        {
            return type switch
            {
                EnemyType.Giant => 6f,
                EnemyType.Boss => 8f,
                EnemyType.Siege => 5f,
                EnemyType.Knight => 4f,
                _ => 3f
            };
        }

        private static WriteableBitmap ConvertToWriteableBitmap(SKSurface surface, SKImageInfo imageInfo)
        {
            try
            {
                var writeableBitmap = new WriteableBitmap(imageInfo.Width, imageInfo.Height, 96, 96, PixelFormats.Bgra32, null);
                writeableBitmap.Lock();

                unsafe
                {
                    var ptr = (byte*)writeableBitmap.BackBuffer;

                    // Doğru ReadPixels kullanımı - tüm parametreleri belirt
                    var success = surface.ReadPixels(imageInfo, (IntPtr)ptr, writeableBitmap.BackBufferStride, 0, 0);

                    if (success)
                    {
                        writeableBitmap.AddDirtyRect(new Int32Rect(0, 0, imageInfo.Width, imageInfo.Height));
                    }
                }

                writeableBitmap.Unlock();
                return writeableBitmap;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SkiaSharp conversion error: {ex.Message}");
                return CreateEmptyBitmap(imageInfo.Width, imageInfo.Height);
            }
        }

        private static WriteableBitmap CreateEmptyBitmap(int width, int height)
        {
            try
            {
                var bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
                bitmap.Lock();

                // Fill with green background
                unsafe
                {
                    var ptr = (uint*)bitmap.BackBuffer;
                    var pixelCount = width * height;
                    uint greenColor = 0xFF00FF00; // ARGB format: Alpha=255, Red=0, Green=255, Blue=0

                    for (int i = 0; i < pixelCount; i++)
                    {
                        ptr[i] = greenColor;
                    }
                }

                bitmap.AddDirtyRect(new Int32Rect(0, 0, width, height));
                bitmap.Unlock();
                return bitmap;
            }
            catch
            {
                // Fallback for any creation issues
                return new WriteableBitmap(1, 1, 96, 96, PixelFormats.Bgra32, null);
            }
        }

        // Backward compatibility methods
        public static WriteableBitmap RenderWithBuildingsAndCitizens(GameMap map, List<Citizen> citizens, int tileSize)
        {
            return RenderWithBuildingsAndEnemies(map, citizens, new List<Enemy>(), tileSize);
        }

        public static WriteableBitmap RenderWithBuildings(GameMap map, int tileSize)
        {
            return RenderWithBuildingsAndCitizens(map, new List<Citizen>(), tileSize);
        }
    }
}
