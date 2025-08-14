using WPFUI.Models;

namespace WPFUI.Services
{
    public static class MapGeneratorService
    {
        /// <summary>
        /// FastNoiseLite ile 2D mantıksal tile haritası üretir (TileType[,]).
        /// </summary>
        public static TileType[,] GenerateLogicalMap(
            int width,
            int height,
            int seed = 1337,
            float frequency = 0.05f,
            FastNoiseLite.NoiseType noiseType = FastNoiseLite.NoiseType.Value,
            FastNoiseLite.FractalType fractal = FastNoiseLite.FractalType.PingPong,
            int octaves = 4,
            float lacunarity = 2f,
            float gain = 0.5f)
        {
            var noise = new FastNoiseLite(seed);
            noise.SetNoiseType(noiseType);
            noise.SetFrequency(frequency);
            noise.SetFractalType(fractal);
            noise.SetFractalOctaves(octaves);
            noise.SetFractalLacunarity(lacunarity);
            noise.SetFractalGain(gain);

            var map = new TileType[height, width];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // -1..1 arası değer
                    float v = noise.GetNoise(x, y);
                    // 0..1 normalize
                    float n = (v + 1f) * 0.5f;

                    // Basit eşik tabanlı biyom ataması – dilediğin gibi ayarlayabilirsin
                    map[y, x] = n switch
                    {
                        < 0.25f => TileType.Water,
                        < 0.50f => TileType.Grass,
                        < 0.70f => TileType.Forest,
                        < 0.85f => TileType.Stone,
                        < 0.90f => TileType.IronOre,
                        < 0.99f => TileType.Coal,
                        _ => TileType.Water
                    };
                }
            }

            return map;
        }
      
        public static GameMap GenerateGameMap(
            int width,
            int height,
            int tileSize,
            int seed = 1337,
            float frequency = 0.05f,
            FastNoiseLite.NoiseType noiseType = FastNoiseLite.NoiseType.Value,
            FastNoiseLite.FractalType fractal = FastNoiseLite.FractalType.PingPong,
            int octaves = 4,
            float lacunarity = 2f,
            float gain = 0.5f)
        {
            var gameMap = new GameMap(width, height, tileSize);
            var logicalMap = GenerateLogicalMap(width, height, seed, frequency, noiseType, fractal, octaves, lacunarity, gain);
            gameMap.Tiles = logicalMap;
            return gameMap;
        }
    }
}
