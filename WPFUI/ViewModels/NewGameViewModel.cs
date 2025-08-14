using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using WPFUI.Commands;
using WPFUI.Models;
using WPFUI.Services;

namespace WPFUI.ViewModels
{
    public class NewGameViewModel : ViewModelBase
    {
        private GameMap _gameMap;
        public GameMap GameMap
        {
            get => _gameMap;
            set { _gameMap = value; OnPropertyChanged(); }
        }

        private WriteableBitmap _mapImage;
        public WriteableBitmap MapImage
        {
            get => _mapImage;
            set { _mapImage = value; OnPropertyChanged(); }
        }

        private int _mapWidth = 100;
        public int MapWidth
        {
            get => _mapWidth;
            set
            {
                _mapWidth = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(MapWidthInPixels));
                GenerateMap();
            }
        }

        private int _mapHeight = 100;
        public int MapHeight
        {
            get => _mapHeight;
            set
            {
                _mapHeight = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(MapHeightInPixels));
                GenerateMap();
            }
        }

        private int _tileSize = 10;
        public int TileSize
        {
            get => _tileSize;
            set
            {
                _tileSize = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(MapWidthInPixels));
                OnPropertyChanged(nameof(MapHeightInPixels));
                GenerateMap();
            }
        }

        private int _seed = 1881;
        public int Seed
        {
            get => _seed;
            set
            {
                _seed = value;
                OnPropertyChanged();
                GenerateMap();
            }
        }

        private float _frequency = 0.05f;
        public float Frequency
        {
            get => _frequency;
            set
            {
                _frequency = value;
                OnPropertyChanged();
                GenerateMap();
            }
        }

        public ObservableCollection<FastNoiseLite.NoiseType> NoiseTypes { get; } = new ObservableCollection<FastNoiseLite.NoiseType>(Enum.GetValues(typeof(FastNoiseLite.NoiseType)).Cast<FastNoiseLite.NoiseType>());
        private FastNoiseLite.NoiseType _selectedNoiseType = FastNoiseLite.NoiseType.Value;
        public FastNoiseLite.NoiseType SelectedNoiseType
        {
            get => _selectedNoiseType;
            set
            {
                _selectedNoiseType = value;
                OnPropertyChanged();
                GenerateMap();
            }
        }

        public ObservableCollection<FastNoiseLite.FractalType> FractalTypes { get; } = new ObservableCollection<FastNoiseLite.FractalType>(Enum.GetValues(typeof(FastNoiseLite.FractalType)).Cast<FastNoiseLite.FractalType>());
        private FastNoiseLite.FractalType _selectedFractalType = FastNoiseLite.FractalType.PingPong;
        public FastNoiseLite.FractalType SelectedFractalType
        {
            get => _selectedFractalType;
            set
            {
                _selectedFractalType = value;
                OnPropertyChanged();
                GenerateMap();
            }
        }

        private int _octaves = 4;
        public int Octaves
        {
            get => _octaves;
            set
            {
                _octaves = value;
                OnPropertyChanged();
                GenerateMap();
            }
        }

        private float _lacunarity = 2f;
        public float Lacunarity
        {
            get => _lacunarity;
            set
            {
                _lacunarity = value;
                OnPropertyChanged();
                GenerateMap();
            }
        }

        private float _gain = 0.5f;
        public float Gain
        {
            get => _gain;
            set
            {
                _gain = value;
                OnPropertyChanged();
                GenerateMap();
            }
        }

        public int MapWidthInPixels => MapWidth * TileSize;
        public int MapHeightInPixels => MapHeight * TileSize;

        public ICommand StartGameCommand { get; set; }
        public ICommand NavigateToBackCommand { get; }

        public NewGameViewModel()
        {
            // Başlangıçta boş bir GameMap oluştur ve render et
            GenerateMap();
            StartGameCommand = new RelayCommand(StartGame);
            NavigateToBackCommand = new RelayCommand(NavigateToBack);
        }

        private void NavigateToBack(object obj)
        {
            GlobalVariables.Navigator.GoBack();
        }

        private void StartGame(object obj)
        {
            if (GameMap == null) GenerateMap();
            GlobalVariables.Navigator.Navigate("Game", GameMap);
        }

        private void GenerateMap()
        {
            GameMap = MapGeneratorService.GenerateGameMap(MapWidth, MapHeight, TileSize, Seed, Frequency, SelectedNoiseType, SelectedFractalType, Octaves, Lacunarity, Gain);
            
            // SkiaMapRendererService'in RenderWithBuildings metodunu kullan
            // Henüz citizen ve enemy olmadığı için boş listeler gönder
            MapImage = SkiaMapRendererService.RenderWithBuildings(GameMap, TileSize);
        }
    }
}
