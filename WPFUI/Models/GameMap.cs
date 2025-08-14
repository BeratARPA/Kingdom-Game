namespace WPFUI.Models
{
    public class GameMap
    {
        public TileType[,] Tiles { get; set; }
        public BuildingType[,] Buildings { get; private set; }
        public int Width => Tiles.GetLength(1);
        public int Height => Tiles.GetLength(0);
        public int TileSize { get; }

        public GameMap(int width, int height, int tileSize)
        {
            Tiles = new TileType[height, width];
            Buildings = new BuildingType[height, width];
            TileSize = tileSize;

            // Başlangıçta tüm binalar yok (None)
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    Buildings[y, x] = BuildingType.None;
        }

        public bool CanPlaceBuilding(int x, int y, BuildingType buildingType)
        {
            if (x < 0 || y < 0 || y >= Height || x >= Width)
                return false;

            if (Buildings[y, x] != BuildingType.None)
                return false; // Zaten bina var

            return buildingType switch
            {
                BuildingType.LumberMill => Tiles[y, x] == TileType.Forest,
                BuildingType.CoalMine => Tiles[y, x] == TileType.Coal,
                BuildingType.IronMine => Tiles[y, x] == TileType.IronOre,
                _ => true // Diğer bina tipleri için varsayılan olarak true
            };
        }

        public bool PlaceBuilding(int x, int y, BuildingType buildingType)
        {
            if (!CanPlaceBuilding(x, y, buildingType))
                return false;

            Buildings[y, x] = buildingType;
            return true;
        }

        public TileType GetTile(int x, int y)
        {
            if (x >= 0 && y >= 0 && y < Height && x < Width)
                return Tiles[y, x];
            return TileType.Grass;
        }
    
        public BuildingType GetBuilding(int x, int y)
        {
            if (x >= 0 && y >= 0 && y < Height && x < Width)
                return Buildings[y, x];
            return BuildingType.None;
        }      

        public (int x, int y) GetTileIndexFromPixel(int px, int py)
        {
            return (px / TileSize, py / TileSize);
        }
    }
}
