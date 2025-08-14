using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WPFUI.AI;
using WPFUI.Commands;
using WPFUI.Models;
using WPFUI.Services;

namespace WPFUI.ViewModels
{
    public class GameViewModel : ViewModelBase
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

        // Game Pause/Resume System
        private bool _isPaused = false;
        public bool IsPaused
        {
            get => _isPaused;
            set 
            { 
                _isPaused = value; 
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(PauseButtonText));
                OnPropertyChanged(nameof(GameStateText));
                
                if (_isPaused)
                {
                    _timer?.Stop();
                    DebugConsoleService.Log("⏸️ Game PAUSED");
                }
                else
                {
                    _timer?.Start();
                    DebugConsoleService.Log("▶️ Game RESUMED");
                }
            }
        }

        public string PauseButtonText => IsPaused ? "▶️ Başlat" : "⏸️ Durdur";

        // Game State
        private GameState _currentGameState = GameState.Building;
        public GameState CurrentGameState
        {
            get => _currentGameState;
            set { _currentGameState = value; OnPropertyChanged(); OnPropertyChanged(nameof(GameStateText)); }
        }

        // Add these properties for UI binding
        public int SoldierCount => Citizens.Count(c => c.IsSoldier && c.IsAlive);
        public int CivilianCount => Citizens.Count(c => !c.IsSoldier && c.IsAlive);
        public int EnemyCount => ActiveEnemies.Count(e => e.IsAlive);

        // Update GameStateText to be more concise and clear for the UI
        public string GameStateText 
        { 
            get 
            {
                string pauseStatus = IsPaused ? " [DURDURULDU]" : "";
                string baseText = CurrentGameState switch
                {
                    GameState.Building => $"İnşaat Modu - Sonraki dalga {TimeUntilNextWave:F0}s",
                    GameState.Preparing => $"Dalga {CurrentWaveNumber} Hazırlığı - {PreparationTimeLeft:F0}s",
                    GameState.Combat => $"Dalga {CurrentWaveNumber} - Savaş Devam Ediyor",
                    GameState.Victory => "🎉 Zafer!",
                    GameState.Defeat => "💀 Yenilgi!",
                    _ => "Bilinmeyen Durum"
                };
                return baseText + pauseStatus;
            }
        }

        // Wave System - Automatic timing
        public List<WaveDefinition> Waves { get; private set; } = new();
        private int _currentWaveIndex = 0;
        public int CurrentWaveNumber => _currentWaveIndex + 1;
        private float _preparationTimeLeft = 0f;
        public float PreparationTimeLeft
        {
            get => _preparationTimeLeft;
            set { _preparationTimeLeft = value; OnPropertyChanged(); OnPropertyChanged(nameof(GameStateText)); }
        }

        // Auto wave timing
        private float _timeUntilNextWave = 300f; // 5 minutes initial
        public float TimeUntilNextWave
        {
            get => _timeUntilNextWave;
            set { _timeUntilNextWave = value; OnPropertyChanged(); OnPropertyChanged(nameof(GameStateText)); }
        }

        private WaveDefinition? _currentWave;
        private List<EnemySpawn> _remainingSpawns = new();
        private float _nextSpawnTime = 0f;
        private int _currentSpawnIndex = 0;    

        // Enemies
        public List<Enemy> ActiveEnemies { get; private set; } = new();
        private int _enemyIdCounter = 1;

        // Defense Buildings
        public List<DefenseTower> DefenseTowers { get; private set; } = new();
        
        // Construction System
        public List<ConstructionSite> ActiveConstructions { get; private set; } = new();

        // Soldiers and combat
        public List<Citizen> Soldiers => Citizens.Where(c => c.IsSoldier).ToList();

        // UI
        public ObservableCollection<BuildingType> BuildingTypes { get; } = new ObservableCollection<BuildingType>(
            Enum.GetValues(typeof(BuildingType)).Cast<BuildingType>().Where(b => b != BuildingType.None));

        private BuildingType _selectedBuilding = BuildingType.House;
        public BuildingType SelectedBuilding
        {
            get => _selectedBuilding;
            set { _selectedBuilding = value; OnPropertyChanged(); }
        }

        // Resources & Citizens
        public Models.ResourceManager ResourceManager { get; private set; } = new Models.ResourceManager();
        public List<Citizen> Citizens { get; private set; } = new List<Citizen>();
        private int _citizenIdCounter = 1;
        private Random _random = new Random();

        // 🎯 MODERN AI SYSTEM
        private AdvancedAIManager _aiManager;

        // 👷 MANUAL JOB ASSIGNMENT SYSTEM
        private JobAssignmentService _jobAssignmentService;
        public JobAssignmentService JobAssignmentService => _jobAssignmentService;

        // Building and citizen management for UI
        private ObservableCollection<BuildingInfo> _buildings = new();
        public ObservableCollection<BuildingInfo> Buildings
        {
            get => _buildings;
            set { _buildings = value; OnPropertyChanged(); }
        }

        private ObservableCollection<Citizen> _unemployedCitizens = new();
        public ObservableCollection<Citizen> UnemployedCitizens
        {
            get => _unemployedCitizens;
            set { _unemployedCitizens = value; OnPropertyChanged(); }
        }

        // Commands for job assignment
        public ICommand AssignCitizenCommand { get; }
        public ICommand UnassignCitizenCommand { get; }
        public ICommand RefreshJobAssignmentsCommand { get; }

        // Timers
        private DispatcherTimer _timer;
        private DateTime _lastUpdate = DateTime.Now;
        private DateTime _lastResourceTick = DateTime.Now;

        // Performance optimization
        private DateTime _lastCitizenCleanup = DateTime.Now;
        private DateTime _lastEnemyCleanup = DateTime.Now;

        // Commands
        public ICommand SelectBuildingCommand { get; }
        public ICommand PauseResumeCommand { get; }

        public GameViewModel()
        {
            SelectBuildingCommand = new RelayCommand(param =>
            {
                if (param is BuildingType buildingType)
                    SelectedBuilding = buildingType;
            });

            PauseResumeCommand = new RelayCommand(_ => TogglePause());

            // Initialize job assignment commands
            AssignCitizenCommand = new RelayCommand(param => 
            {
                if (param is object[] parameters && parameters.Length == 3)
                {
                    if (parameters[0] is int citizenId && parameters[1] is int buildingX && parameters[2] is int buildingY)
                    {
                        AssignCitizenToBuilding(citizenId, buildingX, buildingY);
                    }
                }
            });

            UnassignCitizenCommand = new RelayCommand(param =>
            {
                if (param is int citizenId)
                {
                    UnassignCitizenFromJob(citizenId);
                }
            });

            RefreshJobAssignmentsCommand = new RelayCommand(_ => RefreshJobAssignments());

            InitializeGame();

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(16) // ~60 FPS
            };
            _timer.Tick += (s, e) => GameUpdate();
            _timer.Start();
        }

        public void TogglePause()
        {
            IsPaused = !IsPaused;
        }

        private void InitializeGame()
        {
            Waves = WaveManager.GenerateWaves();
            DebugConsoleService.Log($"🎯 Game initialized with {Waves.Count} waves");
            DebugConsoleService.Log("⏰ First wave will start in 5 minutes - use this time to build defenses!");
        }

        public void SetParameter(dynamic parameter)
        {
            if (parameter is GameMap gameMap)
            {
                _gameMap = gameMap;
                NavigationSystem.Initialize(_gameMap);
                ResourceManager.GiveStartingResources();

                // 🧠 Initialize Modern AI System (but disable automatic job assignment)
                _aiManager = new AdvancedAIManager(_gameMap, Citizens, ActiveEnemies, ResourceManager);

                // 👷 Initialize Manual Job Assignment System
                _jobAssignmentService = new JobAssignmentService(_gameMap);

                SpawnInitialCitizens();
                RefreshJobAssignments();
                RenderMap();

                DebugConsoleService.Log("🧠 AI: Advanced Behavior System initialized!");
                DebugConsoleService.Log("👷 Manual Job Assignment System initialized!");
                DebugConsoleService.Log("✅ Game map loaded and ready!");
                DebugConsoleService.Log("⌨️ Press SPACE to pause/resume the game anytime!");
                DebugConsoleService.Log("💡 TIP: Use the Job Assignment panel to manually assign citizens to buildings!");
            }
        }

        private void GameUpdate()
        {
            // If game is paused, don't update anything except rendering
            if (IsPaused)
            {
                RenderMap(); // Still render map so UI doesn't freeze
                return;
            }

            DateTime now = DateTime.Now;
            float deltaTime = (float)(now - _lastUpdate).TotalSeconds;
            _lastUpdate = now;

            // Cap deltaTime to prevent large jumps
            deltaTime = Math.Min(deltaTime, 0.1f);

            NavigationSystem.UpdateOccupancy(Citizens);

            // 🧠 AI SYSTEM UPDATE - But with DISABLED automatic job assignment
            if (_aiManager != null)
            {
                _aiManager.Update(deltaTime, Citizens, ActiveEnemies);
            }

            // State-based updates
            switch (CurrentGameState)
            {
                case GameState.Building:
                    UpdateBuildingMode(deltaTime);
                    break;
                case GameState.Preparing:
                    UpdatePreparation(deltaTime);
                    break;
                case GameState.Combat:
                    UpdateCombat(deltaTime);
                    break;
            }

            // Simplified entity updates (AI handles behavior, we just handle movement)
            UpdateCitizensMovement(deltaTime);
            UpdateEnemiesMovement(deltaTime);
            UpdateDefenseTowers(deltaTime);

            // Resource tick
            if ((now - _lastResourceTick).TotalSeconds >= 1.0)
            {
                ResourceTick();
                _lastResourceTick = now;
            }

            // Performance cleanup
            if ((now - _lastCitizenCleanup).TotalSeconds >= 5.0)
            {
                CleanupDeadCitizens();
                RefreshJobAssignments(); // Refresh job assignments after cleanup
                _lastCitizenCleanup = now;
            }

            if ((now - _lastEnemyCleanup).TotalSeconds >= 2.0)
            {
                CleanupDeadEnemies();
                _lastEnemyCleanup = now;
            }

            RenderMap();
        }

        private void SendCitizensToSafety()
        {
            // Force all non-soldier citizens to immediately go to safety
            foreach (var citizen in Citizens.Where(c => c.IsAlive && !c.IsSoldier && !c.IsInSafety))
            {
                // Clear any current work assignments during war
                citizen.WorkPlace = BuildingType.None;
                citizen.WorkPlaceX = -1;
                citizen.WorkPlaceY = -1;
                citizen.State = CitizenState.Fleeing;
                citizen.CurrentPath.Clear();
                
                DebugConsoleService.Log($"🏃 Citizen {citizen.Id} is fleeing to safety!");
            }
            
            DebugConsoleService.Log("⚠️ All civilians ordered to safety - soldiers will defend!");
        }

        // MISSING METHODS - Adding them back
        public void HandleClick(int pixelX, int pixelY)
        {
            if (CurrentGameState != GameState.Building && CurrentGameState != GameState.Preparing)
            {
                DebugConsoleService.LogWarning("⚠️ Can only build during building or preparation phase!");
                return;
            }

            if (SelectedBuilding == BuildingType.None) return;

            var (x, y) = _gameMap.GetTileIndexFromPixel(pixelX, pixelY);

            if (Models.ResourceManager.BuildingCosts.TryGetValue(SelectedBuilding, out var cost))
            {
                if (!ResourceManager.HasEnoughResources(cost))
                {
                    DebugConsoleService.LogError($"❌ Cannot build {SelectedBuilding} - insufficient resources!");
                    return;
                }
            }

            if (_gameMap.PlaceBuilding(x, y, SelectedBuilding))
            {
                if (cost != null)
                {
                    ResourceManager.ConsumeResources(cost);
                }

                CreateDefenseTower(x, y, SelectedBuilding);

                if (SelectedBuilding == BuildingType.Barracks)
                {
                    _aiManager?.NotifyNewBarracks(x, y);
                }

                RefreshJobAssignments();
                DebugConsoleService.Log($"🏗️ Built {SelectedBuilding} at ({x}, {y})");
            }
        }

        public void SpawnCitizen()
        {
            var rand = new Random();
            int spawnX = -1, spawnY = -1;

            for (int attempt = 0; attempt < 50; attempt++)
            {
                int testX = rand.Next(2, _gameMap.Width - 2);
                int testY = rand.Next(2, _gameMap.Height - 2);

                var tileType = _gameMap.GetTile(testX, testY);
                if (tileType == TileType.Grass || tileType == TileType.Forest)
                {
                    spawnX = testX;
                    spawnY = testY;
                    break;
                }
            }

            if (spawnX == -1)
            {
                spawnX = _gameMap.Width / 2;
                spawnY = _gameMap.Height / 2;
            }

            var citizen = new Citizen
            {
                Id = _citizenIdCounter++,
                Name = $"Citizen {_citizenIdCounter}",
                X = spawnX * _gameMap.TileSize + _gameMap.TileSize / 2,
                Y = spawnY * _gameMap.TileSize + _gameMap.TileSize / 2,
                BaseSpeed = rand.Next(20, 50),
                Energy = 100f,
                Hunger = rand.Next(20, 50)
            };

            citizen.TileX = spawnX;
            citizen.TileY = spawnY;

            Citizens.Add(citizen);
            OnPropertyChanged(nameof(SoldierCount));
            OnPropertyChanged(nameof(CivilianCount));
            ResourceManager.Population = Citizens.Count;

            RefreshJobAssignments();
            DebugConsoleService.Log($"👤 Spawned Citizen {citizen.Id} at ({spawnX}, {spawnY})");
        }

        public void AssignCitizenToBuilding(int citizenId, int buildingX, int buildingY)
        {
            if (_jobAssignmentService.AssignCitizenToBuilding(citizenId, buildingX, buildingY, Citizens))
            {
                RefreshJobAssignments();
                DebugConsoleService.Log($"✅ Successfully assigned citizen {citizenId} to building at ({buildingX}, {buildingY})");
            }
            else
            {
                DebugConsoleService.LogError($"❌ Failed to assign citizen {citizenId} to building at ({buildingX}, {buildingY})");
            }
        }

        public void UnassignCitizenFromJob(int citizenId)
        {
            var citizen = Citizens.FirstOrDefault(c => c.Id == citizenId);
            if (citizen != null)
            {
                citizen.WorkPlace = BuildingType.None;
                citizen.WorkPlaceX = -1;
                citizen.WorkPlaceY = -1;
                citizen.State = CitizenState.Idle;
                citizen.CurrentPath.Clear();
            }

            if (_jobAssignmentService.UnassignCitizen(citizenId))
            {
                RefreshJobAssignments();
                DebugConsoleService.Log($"✅ Successfully unassigned citizen {citizenId} from their job");
            }
        }

        public void RefreshJobAssignments()
        {
            if (_jobAssignmentService == null) return;

            _jobAssignmentService.CleanupAssignments(Citizens);
            _jobAssignmentService.ForceRefreshAssignments(Citizens);

            var buildingsList = _jobAssignmentService.GetAllBuildings();
            Buildings.Clear();
            foreach (var building in buildingsList)
            {
                Buildings.Add(building);
            }

            var unemployed = _jobAssignmentService.GetUnemployedCitizens(Citizens);
            UnemployedCitizens.Clear();
            foreach (var citizen in unemployed)
            {
                UnemployedCitizens.Add(citizen);
            }

            OnPropertyChanged(nameof(Buildings));
            OnPropertyChanged(nameof(UnemployedCitizens));
        }

        private void CreateDefenseTower(int x, int y, BuildingType buildingType)
        {
            DefenseTower? tower = buildingType switch
            {
                BuildingType.DefenseTower => new ArcherTower(x, y),
                _ => null
            };

            if (tower != null)
            {
                DefenseTowers.Add(tower);
                DebugConsoleService.Log($"🏰 Defense tower {buildingType} created at ({x}, {y})");
            }
        }

        private void SpawnInitialCitizens()
        {
            for (int i = 0; i < 3; i++)
            {
                SpawnCitizen();
            }
            DebugConsoleService.Log("👥 Spawned initial 3 citizens");
        }

        private void RenderMap()
        {
            if (_gameMap != null)
            {
                MapImage = SkiaMapRendererService.RenderWithBuildingsAndEnemies(_gameMap, Citizens, ActiveEnemies, _gameMap.TileSize);
            }
        }

        private void UpdateCitizensMovement(float deltaTime)
        {
            bool countsChanged = false;

            for (int i = Citizens.Count - 1; i >= 0; i--)
            {
                var citizen = Citizens[i];
                
                citizen.Update(deltaTime, _gameMap.Width, _gameMap.Height, _gameMap.TileSize);

                if (!citizen.IsAlive)
                {
                    _aiManager?.RemoveCitizenTree(citizen.Id);
                    Citizens.RemoveAt(i);
                    countsChanged = true;
                }
            }

            if (countsChanged)
            {
                OnPropertyChanged(nameof(SoldierCount));
                OnPropertyChanged(nameof(CivilianCount));
                ResourceManager.Population = Citizens.Count;
            }
        }

        private void UpdateEnemiesMovement(float deltaTime)
        {
            bool countsChanged = false;

            for (int i = ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = ActiveEnemies[i];
                
                enemy.Update(deltaTime, _gameMap);

                if (enemy.State == EnemyState.Dying && enemy.StateTimer >= 1f)
                {
                    enemy.State = EnemyState.Dead;
                }

                if (enemy.State == EnemyState.Dead)
                {
                    _aiManager?.RemoveEnemyTree(enemy.Id);
                    ActiveEnemies.RemoveAt(i);
                    countsChanged = true;
                }
            }

            if (countsChanged)
            {
                OnPropertyChanged(nameof(EnemyCount));
            }
        }

        private void UpdateDefenseTowers(float deltaTime)
        {
            foreach (var tower in DefenseTowers)
            {
                tower.Update(deltaTime, ActiveEnemies);
            }
        }

        private void ResourceTick()
        {
            if (_gameMap == null) return;

            ResourceManager.ConsumeFoodForPopulation();

            if (_jobAssignmentService != null)
            {
                ResourceManager.ProduceResourcesFromJobs(_jobAssignmentService);
            }

            for (int y = 0; y < _gameMap.Height; y++)
            {
                for (int x = 0; x < _gameMap.Width; x++)
                {
                    var building = _gameMap.GetBuilding(x, y);
                    if (building == BuildingType.House)
                    {
                        if (_random.NextDouble() < 0.01 && ResourceManager.Food > 50 && Citizens.Count < 15)
                        {
                            SpawnCitizen();
                            var newCitizen = Citizens.LastOrDefault();
                            if (newCitizen != null)
                            {
                                _aiManager?.AssignNewHouse(newCitizen.Id, x, y);
                            }
                        }
                    }
                }
            }

            ResourceManager.Population = Citizens.Count;
        }

        private void CleanupDeadCitizens()
        {
            int deadCount = Citizens.RemoveAll(c => !c.IsAlive);
            if (deadCount > 0)
            {
                DebugConsoleService.Log($"🧹 Cleaned up {deadCount} dead citizens");
            }
        }

        private void CleanupDeadEnemies()
        {
            int deadCount = ActiveEnemies.RemoveAll(e => e.State == EnemyState.Dead);
            if (deadCount > 0)
            {
                DebugConsoleService.Log($"🧹 Cleaned up {deadCount} dead enemies");
            }
        }

        private void StartWave()
        {
            CurrentGameState = GameState.Combat;
            _nextSpawnTime = 0f;
            DebugConsoleService.Log($"⚔️ Wave {CurrentWaveNumber} started: {_currentWave?.Name}");
        }

        private void CheckWaveCompletion()
        {
            if (ActiveEnemies.Count(e => e.IsAlive) == 0 && _currentSpawnIndex >= _remainingSpawns.Count)
            {
                CompleteWave();
                return;
            }

            bool hasCriticalBuildings = false;
            for (int y = 0; y < _gameMap.Height && !hasCriticalBuildings; y++)
            {
                for (int x = 0; x < _gameMap.Width && !hasCriticalBuildings; x++)
                {
                    var building = _gameMap.GetBuilding(x, y);
                    if (building == BuildingType.House || building == BuildingType.DefenseTower)
                    {
                        hasCriticalBuildings = true;
                    }
                }
            }

            if (!hasCriticalBuildings && Citizens.Count(c => c.IsAlive) == 0)
            {
                GameOver();
            }
        }

        private void CompleteWave()
        {
            DebugConsoleService.Log($"🎉 Wave {CurrentWaveNumber} completed!");

            if (_currentWave != null)
            {
                foreach (var reward in _currentWave.CompletionRewards)
                {
                    switch (reward.Key)
                    {
                        case ResourceType.Wood: 
                            ResourceManager.AddWood(reward.Value);
                            break;
                        case ResourceType.Coal: 
                            ResourceManager.AddCoal(reward.Value);
                            break;
                        case ResourceType.Iron: 
                            ResourceManager.AddIron(reward.Value);
                            break;
                        case ResourceType.Food: 
                            ResourceManager.AddFood(reward.Value);
                            break;
                    }
                }
            }

            ReleaseCitizensFromSafety();
            _currentWaveIndex++;

            if (_currentWaveIndex >= Waves.Count)
            {
                Victory();
            }
            else
            {
                CurrentGameState = GameState.Building;
                float baseTime = 300f;
                float difficultyMultiplier = 1f + (_currentWaveIndex * 0.2f);
                TimeUntilNextWave = baseTime * difficultyMultiplier;
            }
        }

        private void ReleaseCitizensFromSafety()
        {
            foreach (var citizen in Citizens.Where(c => c.IsInSafety))
            {
                citizen.ExitSafety();
            }
            DebugConsoleService.Log("✅ Citizens released from safety");
        }

        private void Victory()
        {
            CurrentGameState = GameState.Victory;
            DebugConsoleService.Log("🎉 VICTORY! All waves completed!");
        }

        private void GameOver()
        {
            CurrentGameState = GameState.Defeat;
            DebugConsoleService.Log("💀 GAME OVER! Your kingdom has fallen!");
        }

        private void PrepareNextWave()
        {
            if (_currentWaveIndex >= Waves.Count) return;

            _currentWave = Waves[_currentWaveIndex];
            _remainingSpawns = new List<EnemySpawn>(_currentWave.Enemies);
            _currentSpawnIndex = 0;
            _nextSpawnTime = 0f;

            PreparationTimeLeft = _currentWave.PreparationTime;
            CurrentGameState = GameState.Preparing;

            DebugConsoleService.Log($"⚔️ Preparing for Wave {CurrentWaveNumber}: {_currentWave.Name}");
        }

        private void SpawnEnemyGroup(EnemySpawn spawn)
        {
            for (int i = 0; i < spawn.Count; i++)
            {
                var spawnPos = GetSpawnPosition(spawn.SpawnSide);
                var enemy = Enemy.CreateEnemy(spawn.Type, spawnPos.x, spawnPos.y);
                enemy.Id = _enemyIdCounter++;

                ActiveEnemies.Add(enemy);
                DebugConsoleService.Log($"💀 Spawned {spawn.Type} #{enemy.Id}");
            }
        }

        private (float x, float y) GetSpawnPosition(SpawnSide side)
        {
            var random = new Random();
            float mapWidth = _gameMap.Width * _gameMap.TileSize;
            float mapHeight = _gameMap.Height * _gameMap.TileSize;

            if (side == SpawnSide.Random)
            {
                side = (SpawnSide)random.Next(0, 4);
            }

            return side switch
            {
                SpawnSide.North => (random.Next(0, (int)mapWidth), 0),
                SpawnSide.South => (random.Next(0, (int)mapWidth), mapHeight - 32),
                SpawnSide.East => (mapWidth - 32, random.Next(0, (int)mapHeight)),
                SpawnSide.West => (0, random.Next(0, (int)mapHeight)),
                _ => (0, 0)
            };
        }

        private void UpdateBuildingMode(float deltaTime)
        {
            TimeUntilNextWave -= deltaTime;
            UpdateConstructions(deltaTime);
            if (TimeUntilNextWave <= 0)
            {
                PrepareNextWave();
            }
        }

        private void UpdatePreparation(float deltaTime)
        {
            PreparationTimeLeft -= deltaTime;
            UpdateConstructions(deltaTime);

            if (PreparationTimeLeft <= 30f)
            {
                SendCitizensToSafety();
            }

            if (PreparationTimeLeft <= 0)
            {
                StartWave();
            }
        }

        private void UpdateCombat(float deltaTime)
        {
            UpdateEnemySpawning(deltaTime);
            UpdateConstructions(deltaTime);
            CheckWaveCompletion();
        }

        private void UpdateEnemySpawning(float deltaTime)
        {
            if (_currentWave == null || _remainingSpawns.Count == 0) return;

            _nextSpawnTime -= deltaTime;

            if (_nextSpawnTime <= 0 && _currentSpawnIndex < _remainingSpawns.Count)
            {
                var spawn = _remainingSpawns[_currentSpawnIndex];
                SpawnEnemyGroup(spawn);

                _currentSpawnIndex++;
                _nextSpawnTime = _currentWave.SpawnInterval;

                if (_currentSpawnIndex < _remainingSpawns.Count)
                {
                    _nextSpawnTime += _remainingSpawns[_currentSpawnIndex].DelayAfterPrevious;
                }
            }
        }

        private void UpdateConstructions(float deltaTime)
        {
            for (int i = ActiveConstructions.Count - 1; i >= 0; i--)
            {
                var construction = ActiveConstructions[i];
                construction.Update(deltaTime);

                if (construction.IsComplete)
                {
                    // Complete the building
                    _gameMap.PlaceBuilding(construction.X, construction.Y, construction.TargetBuildingType);
                    CreateDefenseTower(construction.X, construction.Y, construction.TargetBuildingType);

                    // Notify AI manager about new barracks
                    if (construction.TargetBuildingType == BuildingType.Barracks)
                    {
                        _aiManager?.NotifyNewBarracks(construction.X, construction.Y);
                    }

                    // Refresh job assignments to show new building
                    RefreshJobAssignments();

                    DebugConsoleService.Log($"🏗️ Construction completed: {construction.TargetBuildingType} at ({construction.X}, {construction.Y})");
                    ActiveConstructions.RemoveAt(i);
                }
                else
                {
                    // Show construction progress occasionally
                    if ((int)(construction.ElapsedTime * 4) != (int)((construction.ElapsedTime - deltaTime) * 4))
                    {
                        DebugConsoleService.Log($"🔨 Building {construction.TargetBuildingType} at ({construction.X}, {construction.Y}) - Progress: {construction.Progress:P0}");
                    }
                }
            }
        }
    }
}