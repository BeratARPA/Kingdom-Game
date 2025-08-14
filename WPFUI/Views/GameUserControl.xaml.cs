using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WPFUI.Models;
using WPFUI.Services;
using WPFUI.ViewModels;

namespace WPFUI.Views
{
    /// <summary>
    /// Interaction logic for GameUserControl.xaml
    /// </summary>
    public partial class GameUserControl : UserControl
    {
        private GameViewModel? ViewModel => DataContext as GameViewModel;
        private double _currentZoom = 1.0;
        private const double MinZoom = 0.3;
        private const double MaxZoom = 3.0;
        private bool _isMapLoaded = false;

        public GameUserControl()
        {
            InitializeComponent();
            
            // Set the DataContext to a new GameViewModel instance
            DataContext = new GameViewModel();
            
            this.Loaded += GameUserControl_Loaded;
        }

        private void GameUserControl_Loaded(object sender, RoutedEventArgs e)
        {           
            // Center map when first loaded
            if (!_isMapLoaded)
            {
                _isMapLoaded = true;
                Dispatcher.BeginInvoke(() => CenterMapInitial(), System.Windows.Threading.DispatcherPriority.Loaded);
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string buildingTypeString)
            {
                if (Enum.TryParse<BuildingType>(buildingTypeString, out var buildingType))
                {
                    if (ViewModel != null)
                    {
                        ViewModel.SelectedBuilding = buildingType;
                        DebugConsoleService.Log($"Selected building: {buildingType}");
                    }
                }
            }
        }

        private void Image_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Image image && ViewModel != null)
            {
                // Get click position relative to the image
                var position = e.GetPosition(image);

                // Account for zoom - position is already in correct coordinate space
                // because we're getting position relative to the actual image
                int pixelX = (int)position.X;
                int pixelY = (int)position.Y;

                ViewModel.HandleClick(pixelX, pixelY);

                DebugConsoleService.Log($"Map clicked at pixel ({pixelX}, {pixelY}), zoom: {_currentZoom:F2}");
            }
        }

        private void ZoomIn_Click(object sender, RoutedEventArgs e)
        {
            if (_currentZoom < MaxZoom)
            {
                _currentZoom *= 1.2;
                _currentZoom = Math.Min(_currentZoom, MaxZoom);
                ApplyZoom();
                UpdateZoomText();
                DebugConsoleService.Log($"Zoomed in to {_currentZoom:F2}x");
            }
        }

        private void ZoomOut_Click(object sender, RoutedEventArgs e)
        {
            if (_currentZoom > MinZoom)
            {
                _currentZoom /= 1.2;
                _currentZoom = Math.Max(_currentZoom, MinZoom);
                ApplyZoom();
                UpdateZoomText();
                DebugConsoleService.Log($"Zoomed out to {_currentZoom:F2}x");
            }
        }

        private void ResetZoom_Click(object sender, RoutedEventArgs e)
        {
            _currentZoom = 1.0;
            ApplyZoom();
            UpdateZoomText();
            CenterMapInitial();
            DebugConsoleService.Log("Reset zoom to 1.0x and centered map");
        }

        private void CenterMap_Click(object sender, RoutedEventArgs e)
        {
            CenterMapOnCenter();
        }

        private void ApplyZoom()
        {
            // Store current scroll position relative to content
            double horizontalRatio = 0.5;
            double verticalRatio = 0.5;

            if (MapScrollViewer.ScrollableWidth > 0)
                horizontalRatio = MapScrollViewer.HorizontalOffset / MapScrollViewer.ScrollableWidth;
            if (MapScrollViewer.ScrollableHeight > 0)
                verticalRatio = MapScrollViewer.VerticalOffset / MapScrollViewer.ScrollableHeight;

            // Apply zoom
            MapScaleTransform.ScaleX = _currentZoom;
            MapScaleTransform.ScaleY = _currentZoom;

            // Force layout update
            MapContainer.UpdateLayout();

            // Restore relative scroll position
            Dispatcher.BeginInvoke(() =>
            {
                if (MapScrollViewer.ScrollableWidth > 0)
                    MapScrollViewer.ScrollToHorizontalOffset(horizontalRatio * MapScrollViewer.ScrollableWidth);
                if (MapScrollViewer.ScrollableHeight > 0)
                    MapScrollViewer.ScrollToVerticalOffset(verticalRatio * MapScrollViewer.ScrollableHeight);
            }, System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private void UpdateZoomText()
        {
            ZoomText.Text = $"{_currentZoom:F1}x";
        }

        private void CenterMapInitial()
        {
            // Center the map in the viewport
            Dispatcher.BeginInvoke(() =>
            {
                MapContainer.UpdateLayout();

                if (MapScrollViewer.ScrollableWidth > 0)
                {
                    MapScrollViewer.ScrollToHorizontalOffset(MapScrollViewer.ScrollableWidth / 2);
                }
                if (MapScrollViewer.ScrollableHeight > 0)
                {
                    MapScrollViewer.ScrollToVerticalOffset(MapScrollViewer.ScrollableHeight / 2);
                }
            }, System.Windows.Threading.DispatcherPriority.Background);
        }

        private void CenterMapOnCenter()
        {
            if (ViewModel?.GameMap == null) return;

            // Calculate center position
            double mapPixelWidth = ViewModel.GameMap.Width * ViewModel.GameMap.TileSize * _currentZoom;
            double mapPixelHeight = ViewModel.GameMap.Height * ViewModel.GameMap.TileSize * _currentZoom;

            double centerX = mapPixelWidth / 2;
            double centerY = mapPixelHeight / 2;

            // Center on map center
            double targetX = centerX - MapScrollViewer.ViewportWidth / 2;
            double targetY = centerY - MapScrollViewer.ViewportHeight / 2;

            MapScrollViewer.ScrollToHorizontalOffset(Math.Max(0, targetX));
            MapScrollViewer.ScrollToVerticalOffset(Math.Max(0, targetY));

            DebugConsoleService.Log("Centered map on center");
        }

        private void MapScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                // Zoom with Ctrl + Mouse Wheel
                if (e.Delta > 0)
                {
                    ZoomIn_Click(this, new RoutedEventArgs());
                }
                else
                {
                    ZoomOut_Click(this, new RoutedEventArgs());
                }
                e.Handled = true;
            }
        }

        private void MapScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            // Optional: Handle scroll changes if needed
        }

        private void ConsoleInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && sender is TextBox textBox)
            {
                string command = textBox.Text.Trim().ToLowerInvariant();
                textBox.Text = "";

                if (string.IsNullOrEmpty(command)) return;

                ProcessCommand(command);
            }
        }

        private void ProcessCommand(string command)
        {
            if (ViewModel == null) return;

            string[] parts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string baseCommand = parts[0];

            try
            {
                switch (baseCommand)
                {
                    case "spawn_citizen":
                        ViewModel.SpawnCitizen();
                        DebugConsoleService.Log("Spawned a new citizen via command");
                        break;

                    case "add_wood":
                        int wood = parts.Length > 1 && int.TryParse(parts[1], out wood) ? wood : 100;
                        ViewModel.ResourceManager.AddWood(wood);
                        DebugConsoleService.Log($"Added {wood} wood");
                        break;

                    case "add_food":
                        int food = parts.Length > 1 && int.TryParse(parts[1], out food) ? food : 100;
                        ViewModel.ResourceManager.AddFood(food);
                        DebugConsoleService.Log($"Added {food} food");
                        break;

                    case "add_coal":
                        int coal = parts.Length > 1 && int.TryParse(parts[1], out coal) ? coal : 100;
                        ViewModel.ResourceManager.AddCoal(coal);
                        DebugConsoleService.Log($"Added {coal} coal");
                        break;

                    case "add_iron":
                        int iron = parts.Length > 1 && int.TryParse(parts[1], out iron) ? iron : 100;
                        ViewModel.ResourceManager.AddIron(iron);
                        DebugConsoleService.Log($"Added {iron} iron");
                        break;

                    case "kill_enemies":
                        int killedCount = 0;
                        for (int i = ViewModel.ActiveEnemies.Count - 1; i >= 0; i--)
                        {
                            ViewModel.ActiveEnemies[i].Die();
                            killedCount++;
                        }
                        DebugConsoleService.Log($"Killed {killedCount} enemies");
                        break;

                    case "heal_citizens":
                        foreach (var citizen in ViewModel.Citizens.Where(c => c.IsAlive))
                        {
                            citizen.CurrentHealth = citizen.MaxHealth;
                            citizen.Energy = 100f;
                            citizen.Hunger = 0f;
                        }
                        DebugConsoleService.Log("Healed all citizens");
                        break;

                    case "train_soldiers":
                        int count = parts.Length > 1 && int.TryParse(parts[1], out count) ? count : 5;
                        var civilians = ViewModel.Citizens.Where(c => !c.IsSoldier && c.IsAlive).Take(count);
                        int trained = 0;
                        foreach (var citizen in civilians)
                        {
                            citizen.BecomeaSoldier();
                            trained++;
                        }
                        DebugConsoleService.Log($"Trained {trained} soldiers");
                        break;

                    case "set_zoom":
                        if (parts.Length > 1 && double.TryParse(parts[1], out double zoom))
                        {
                            _currentZoom = Math.Clamp(zoom, MinZoom, MaxZoom);
                            ApplyZoom();
                            UpdateZoomText();
                            DebugConsoleService.Log($"Set zoom to {_currentZoom:F2}x");
                        }
                        break;

                    case "center_map":
                        CenterMapOnCenter();
                        break;

                    case "force_wave":
                        ViewModel.TimeUntilNextWave = 0f;
                        DebugConsoleService.Log("Forced next wave to start immediately");
                        break;

                    case "set_wave_timer":
                        if (parts.Length > 1 && float.TryParse(parts[1], out float time))
                        {
                            ViewModel.TimeUntilNextWave = time;
                            DebugConsoleService.Log($"Set wave timer to {time} seconds");
                        }
                        break;

                    case "god_mode":
                        foreach (var citizen in ViewModel.Citizens)
                        {
                            citizen.CurrentHealth = citizen.MaxHealth;
                            citizen.Energy = 100f;
                            citizen.Hunger = 0f;
                        }
                        ViewModel.ResourceManager.AddWood(10000);
                        ViewModel.ResourceManager.AddFood(10000);
                        ViewModel.ResourceManager.AddCoal(10000);
                        ViewModel.ResourceManager.AddIron(10000);
                        DebugConsoleService.Log("God mode activated - infinite resources and healed citizens");
                        break;

                    case "show_stats":
                        ShowGameStats();
                        break;

                    case "clear_enemies":
                        ViewModel.ActiveEnemies.Clear();
                        DebugConsoleService.Log("Cleared all enemies from the map");
                        break;

                    case "peace_mode":
                        ViewModel.TimeUntilNextWave = 999999f;
                        ViewModel.ActiveEnemies.Clear();
                        DebugConsoleService.Log("Peace mode activated - no more waves");
                        break;

                    case "test_click":
                        if (parts.Length >= 3 && int.TryParse(parts[1], out int testX) && int.TryParse(parts[2], out int testY))
                        {
                            ViewModel.HandleClick(testX, testY);
                            DebugConsoleService.Log($"Test click at ({testX}, {testY})");
                        }
                        break;

                    case "pause":
                        if (!ViewModel.IsPaused)
                        {
                            ViewModel.TogglePause();
                        }
                        else
                        {
                            DebugConsoleService.Log("Game is already paused");
                        }
                        break;

                    case "resume":
                        if (ViewModel.IsPaused)
                        {
                            ViewModel.TogglePause();
                        }
                        else
                        {
                            DebugConsoleService.Log("Game is already running");
                        }
                        break;

                    case "toggle_pause":
                        ViewModel.TogglePause();
                        break;

                    case "help":
                        ShowCommands();
                        break;

                    // Job Assignment Commands
                    case "assign_citizen":
                        if (parts.Length >= 4 && 
                            int.TryParse(parts[1], out int citizenId) && 
                            int.TryParse(parts[2], out int buildingX) && 
                            int.TryParse(parts[3], out int buildingY))
                        {
                            ViewModel.AssignCitizenToBuilding(citizenId, buildingX, buildingY);
                            DebugConsoleService.Log($"Attempted to assign citizen {citizenId} to building at ({buildingX}, {buildingY})");
                        }
                        else
                        {
                            DebugConsoleService.LogError("Usage: assign_citizen [citizenId] [buildingX] [buildingY]");
                        }
                        break;

                    case "unassign_citizen":
                        if (parts.Length >= 2 && int.TryParse(parts[1], out int unassignCitizenId))
                        {
                            ViewModel.UnassignCitizenFromJob(unassignCitizenId);
                            DebugConsoleService.Log($"Attempted to unassign citizen {unassignCitizenId}");
                        }
                        else
                        {
                            DebugConsoleService.LogError("Usage: unassign_citizen [citizenId]");
                        }
                        break;

                    case "list_citizens":
                        DebugConsoleService.Log("=== CITIZENS LIST ===");
                        foreach (var citizen in ViewModel.Citizens.Where(c => c.IsAlive))
                        {
                            var jobInfo = ViewModel.JobAssignmentService.GetCitizenJob(citizen.Id);
                            string jobStatus = jobInfo.HasValue ? 
                                $"Working at {jobInfo.Value.building} ({jobInfo.Value.x}, {jobInfo.Value.y})" : 
                                "Unemployed";
                            DebugConsoleService.Log($"  👤 {citizen.Name} (ID: {citizen.Id}) - {jobStatus}");
                        }
                        DebugConsoleService.Log("==================");
                        break;

                    case "list_buildings":
                        DebugConsoleService.Log("=== BUILDINGS LIST ===");
                        foreach (var building in ViewModel.Buildings)
                        {
                            DebugConsoleService.Log($"  🏗️ {building.Type} at ({building.X}, {building.Y}) - {building.CurrentWorkers}/{building.MaxWorkers} workers");
                        }
                        DebugConsoleService.Log("====================");
                        break;

                    case "list_unemployed":
                        DebugConsoleService.Log("=== UNEMPLOYED CITIZENS ===");
                        foreach (var citizen in ViewModel.UnemployedCitizens)
                        {
                            DebugConsoleService.Log($"  👤 {citizen.Name} (ID: {citizen.Id}) - Energy: {citizen.Energy:F0}%, Hunger: {citizen.Hunger:F0}%");
                        }
                        DebugConsoleService.Log($"Total unemployed: {ViewModel.UnemployedCitizens.Count}");
                        DebugConsoleService.Log("=========================");
                        break;

                    case "refresh_jobs":
                        ViewModel.RefreshJobAssignments();
                        DebugConsoleService.Log("Refreshed job assignments");
                        break;

                    case "auto_assign":
                        AutoAssignUnemployedCitizens();
                        break;

                    case "list_available_jobs":
                        DebugConsoleService.Log("=== AVAILABLE JOBS ===");
                        var availableBuildings = ViewModel.Buildings.Where(b => b.HasCapacity).ToList();
                        if (availableBuildings.Any())
                        {
                            foreach (var building in availableBuildings)
                            {
                                DebugConsoleService.Log($"  🏗️ {building.Type} at ({building.X}, {building.Y}) - {building.CurrentWorkers}/{building.MaxWorkers} workers");
                            }
                        }
                        else
                        {
                            DebugConsoleService.Log("  No buildings with available job slots!");
                        }
                        DebugConsoleService.Log("====================");
                        break;

                    case "quick_assign":
                        if (parts.Length >= 2 && int.TryParse(parts[1], out int quickCitizenId))
                        {
                            var availableJob = ViewModel.Buildings.FirstOrDefault(b => b.HasCapacity);
                            if (availableJob != null)
                            {
                                ViewModel.AssignCitizenToBuilding(quickCitizenId, availableJob.X, availableJob.Y);
                                DebugConsoleService.Log($"✅ Quick-assigned citizen {quickCitizenId} to {availableJob.Type} at ({availableJob.X}, {availableJob.Y})");
                            }
                            else
                            {
                                DebugConsoleService.LogError("No available job slots!");
                            }
                        }
                        else
                        {
                            DebugConsoleService.LogError("Usage: quick_assign [citizenId]");
                        }
                        break;

                    case "show_assignment_help":
                        ShowAssignmentHelp();
                        break;

                    default:
                        DebugConsoleService.LogError($"Unknown command: {baseCommand}");
                        DebugConsoleService.Log("Type 'help' for available commands");
                        break;
                }
            }
            catch (Exception ex)
            {
                DebugConsoleService.LogError($"Command error: {ex.Message}");
            }
        }

        private void ShowGameStats()
        {
            if (ViewModel == null) return;

            DebugConsoleService.Log("=== GAME STATISTICS ===");
            DebugConsoleService.Log($"Current Wave: {ViewModel.CurrentWaveNumber}");
            DebugConsoleService.Log($"Game State: {ViewModel.CurrentGameState}");
            DebugConsoleService.Log($"Time Until Next Wave: {ViewModel.TimeUntilNextWave:F0}s");
            DebugConsoleService.Log($"Citizens: {ViewModel.Citizens.Count(c => c.IsAlive)} alive, {ViewModel.Citizens.Count(c => !c.IsAlive)} dead");
            DebugConsoleService.Log($"Soldiers: {ViewModel.Soldiers.Count} trained");
            DebugConsoleService.Log($"Active Enemies: {ViewModel.ActiveEnemies.Count}");
            DebugConsoleService.Log($"Defense Towers: {ViewModel.DefenseTowers.Count}");
            DebugConsoleService.Log($"Resources - Wood: {ViewModel.ResourceManager.Wood}, Food: {ViewModel.ResourceManager.Food}, Coal: {ViewModel.ResourceManager.Coal}, Iron: {ViewModel.ResourceManager.Iron}");
            DebugConsoleService.Log($"Map Zoom: {_currentZoom:F2}x");
            DebugConsoleService.Log("=====================");
        }

        private void ShowCommands()
        {
            DebugConsoleService.Log("=== AVAILABLE COMMANDS ===");
            DebugConsoleService.Log("spawn_citizen - Spawn a new citizen");
            DebugConsoleService.Log("add_wood [amount] - Add wood (default: 100)");
            DebugConsoleService.Log("add_food [amount] - Add food (default: 100)");
            DebugConsoleService.Log("add_coal [amount] - Add coal (default: 100)");
            DebugConsoleService.Log("add_iron [amount] - Add iron (default: 100)");
            DebugConsoleService.Log("kill_enemies - Kill all active enemies");
            DebugConsoleService.Log("heal_citizens - Heal all citizens");
            DebugConsoleService.Log("train_soldiers [count] - Train soldiers (default: 5)");
            DebugConsoleService.Log("set_zoom [factor] - Set map zoom (0.3-3.0)");
            DebugConsoleService.Log("center_map - Center map on center");
            DebugConsoleService.Log("force_wave - Force start next wave immediately");
            DebugConsoleService.Log("set_wave_timer [seconds] - Set wave countdown");
            DebugConsoleService.Log("god_mode - Infinite resources and heal all");
            DebugConsoleService.Log("show_stats - Show game statistics");
            DebugConsoleService.Log("clear_enemies - Remove all enemies");
            DebugConsoleService.Log("peace_mode - Disable future waves");
            DebugConsoleService.Log("test_click [x] [y] - Test building placement at coordinates");
            DebugConsoleService.Log("pause - Pause the game");
            DebugConsoleService.Log("resume - Resume the game");
            DebugConsoleService.Log("toggle_pause - Toggle pause/resume");
            DebugConsoleService.Log("");
            DebugConsoleService.Log("=== JOB ASSIGNMENT COMMANDS ===");
            DebugConsoleService.Log("assign_citizen [citizenId] [buildingX] [buildingY] - Assign citizen to building");
            DebugConsoleService.Log("unassign_citizen [citizenId] - Remove citizen from their job");
            DebugConsoleService.Log("list_citizens - Show all citizens and their jobs");
            DebugConsoleService.Log("list_buildings - Show all buildings and worker counts");
            DebugConsoleService.Log("list_unemployed - Show all unemployed citizens");
            DebugConsoleService.Log("list_available_jobs - Show buildings with open job slots");
            DebugConsoleService.Log("refresh_jobs - Refresh job assignment lists");
            DebugConsoleService.Log("auto_assign - Automatically assign unemployed citizens");
            DebugConsoleService.Log("quick_assign [citizenId] - Assign citizen to first available job");
            DebugConsoleService.Log("show_assignment_help - Show detailed assignment help");
            DebugConsoleService.Log("help - Show this help");
            DebugConsoleService.Log("");
            DebugConsoleService.Log("=== KEYBOARD SHORTCUTS ===");
            DebugConsoleService.Log("SPACE = Pause/Resume Game");
            DebugConsoleService.Log("H=House, F=Farm, L=LumberMill, C=CoalMine, I=IronMine");
            DebugConsoleService.Log("D=DefenseTower, W=Wall, B=Barracks");
            DebugConsoleService.Log("Ctrl+MouseWheel = Zoom, Ctrl++ = Zoom In, Ctrl+- = Zoom Out");
            DebugConsoleService.Log("========================");
        }

        private void ShowAssignmentHelp()
        {
            DebugConsoleService.Log("=== 🎯 CITIZEN ASSIGNMENT HELP ===");
            DebugConsoleService.Log("");
            DebugConsoleService.Log("📋 SUPER EASY ASSIGNMENT METHODS:");
            DebugConsoleService.Log("");
            DebugConsoleService.Log("1️⃣ AUTO ASSIGNMENT (EASIEST):");
            DebugConsoleService.Log("   • Click '🔄 Auto-Assign All' button in Job panel");
            DebugConsoleService.Log("   • All unemployed citizens get jobs automatically!");
            DebugConsoleService.Log("");
            DebugConsoleService.Log("2️⃣ INDIVIDUAL ASSIGNMENT:");
            DebugConsoleService.Log("   • Click '🎯' button next to unemployed citizen");
            DebugConsoleService.Log("   • They get assigned to first available job");
            DebugConsoleService.Log("");
            DebugConsoleService.Log("3️⃣ BUILDING-SPECIFIC ASSIGNMENT:");
            DebugConsoleService.Log("   • Click '➕' button next to any building");
            DebugConsoleService.Log("   • First unemployed citizen gets assigned there");
            DebugConsoleService.Log("");
            DebugConsoleService.Log("4️⃣ CONSOLE COMMANDS (ADVANCED):");
            DebugConsoleService.Log("   • 'auto_assign' - Assign all unemployed");
            DebugConsoleService.Log("   • 'quick_assign [ID]' - Assign specific citizen");
            DebugConsoleService.Log("   • 'assign_citizen [ID] [X] [Y]' - Manual assignment");
            DebugConsoleService.Log("");
            DebugConsoleService.Log("🧹 MANAGEMENT:");
            DebugConsoleService.Log("   • Click '🧹' next to building to remove all workers");
            DebugConsoleService.Log("   • Red counter shows unemployed citizens");
            DebugConsoleService.Log("   • Progress bars show building capacity");
            DebugConsoleService.Log("");
            DebugConsoleService.Log("🏗️ JOB BUILDINGS:");
            DebugConsoleService.Log("   • Farm (2 workers) → Food production");
            DebugConsoleService.Log("   • LumberMill (3 workers) → Wood production");
            DebugConsoleService.Log("   • CoalMine (4 workers) → Coal production");
            DebugConsoleService.Log("   • IronMine (4 workers) → Iron production");
            DebugConsoleService.Log("   • Barracks (3 trainees) → Soldier training");
            DebugConsoleService.Log("");
            DebugConsoleService.Log("💡 PRO TIPS:");
            DebugConsoleService.Log("   • Build Houses to get more citizens");
            DebugConsoleService.Log("   • Soldiers can't work civilian jobs");
            DebugConsoleService.Log("   • Workers automatically produce resources");
            DebugConsoleService.Log("   • Training takes 30 seconds to complete");
            DebugConsoleService.Log("================================");
        }

        private void ClearConsole_Click(object sender, RoutedEventArgs e)
        {
            DebugConsoleService.Clear();
            DebugConsoleService.Log("Console cleared");
        }

        // Handle keyboard shortcuts
        private void UserControl_KeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                switch (e.Key)
                {
                    case Key.OemPlus:
                    case Key.Add:
                        ZoomIn_Click(this, new RoutedEventArgs());
                        e.Handled = true;
                        break;
                    case Key.OemMinus:
                    case Key.Subtract:
                        ZoomOut_Click(this, new RoutedEventArgs());
                        e.Handled = true;
                        break;
                    case Key.D0:
                        ResetZoom_Click(this, new RoutedEventArgs());
                        e.Handled = true;
                        break;
                }
            }

            // Handle pause/resume with SPACE key
            if (e.Key == Key.Space)
            {
                ViewModel?.TogglePause();
                e.Handled = true;
                return;
            }

            // Quick building selection shortcuts
            if (Keyboard.Modifiers == ModifierKeys.None && ViewModel != null)
            {
                switch (e.Key)
                {
                    case Key.H:
                        ViewModel.SelectedBuilding = BuildingType.House;
                        DebugConsoleService.Log("Selected House (H)");
                        break;
                    case Key.F:
                        ViewModel.SelectedBuilding = BuildingType.Farm;
                        DebugConsoleService.Log("Selected Farm (F)");
                        break;
                    case Key.L:
                        ViewModel.SelectedBuilding = BuildingType.LumberMill;
                        DebugConsoleService.Log("Selected Lumber Mill (L)");
                        break;
                    case Key.C:
                        ViewModel.SelectedBuilding = BuildingType.CoalMine;
                        DebugConsoleService.Log("Selected Coal Mine (C)");
                        break;
                    case Key.I:
                        ViewModel.SelectedBuilding = BuildingType.IronMine;
                        DebugConsoleService.Log("Selected Iron Mine (I)");
                        break;
                    case Key.D:
                        ViewModel.SelectedBuilding = BuildingType.DefenseTower;
                        DebugConsoleService.Log("Selected Defense Tower (D)");
                        break;
                    case Key.W:
                        ViewModel.SelectedBuilding = BuildingType.Wall;
                        DebugConsoleService.Log("Selected Wall (W)");
                        break;
                    case Key.B:
                        ViewModel.SelectedBuilding = BuildingType.Barracks;
                        DebugConsoleService.Log("Selected Barracks (B)");
                        break;
                }
            }
        }

        private void AutoAssignUnemployedCitizens()
        {
            // This method is now replaced by AutoAssignButton_Click
            // Keeping for backward compatibility with console commands
            AutoAssignButton_Click(null, null);
        }

        // 🎯 SIMPLIFIED ASSIGNMENT SYSTEM EVENT HANDLERS
        private void AutoAssignButton_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel == null) return;

            int assignedCount = 0;
            var unemployed = ViewModel.UnemployedCitizens.ToList();
            var availableBuildings = ViewModel.Buildings.Where(b => b.HasCapacity).ToList();

            if (!unemployed.Any())
            {
                DebugConsoleService.Log("✅ No unemployed citizens to assign");
                return;
            }

            if (!availableBuildings.Any())
            {
                DebugConsoleService.LogWarning("⚠️ No buildings with available job slots!");
                return;
            }

            foreach (var citizen in unemployed)
            {
                var building = availableBuildings.FirstOrDefault(b => b.HasCapacity);
                if (building != null)
                {
                    ViewModel.AssignCitizenToBuilding(citizen.Id, building.X, building.Y);
                    assignedCount++;
                    
                    // Update the building capacity for next iteration
                    building.CurrentWorkers++;
                    
                    if (building.CurrentWorkers >= building.MaxWorkers)
                    {
                        availableBuildings.Remove(building);
                    }
                }
            }

            DebugConsoleService.Log($"🎯 Auto-assigned {assignedCount} citizens to available buildings");
        }

        private void QuickAssignSingleCitizen_Click(object sender, RoutedEventArgs e)
        {
            DebugConsoleService.Log("🎯 QuickAssignSingleCitizen_Click triggered");
            
            if (ViewModel == null)
            {
                DebugConsoleService.LogError("ViewModel is null");
                return;
            }

            if (sender is not Button button)
            {
                DebugConsoleService.LogError("Sender is not a Button");
                return;
            }

            if (button.CommandParameter is not int citizenId)
            {
                DebugConsoleService.LogError($"CommandParameter is not an int: {button.CommandParameter?.GetType()?.Name ?? "null"}");
                return;
            }

            DebugConsoleService.Log($"🎯 Attempting to quick-assign citizen ID: {citizenId}");

            var availableBuilding = ViewModel.Buildings.FirstOrDefault(b => b.HasCapacity);
            if (availableBuilding != null)
            {
                var citizen = ViewModel.Citizens.FirstOrDefault(c => c.Id == citizenId);
                DebugConsoleService.Log($"🎯 Found available building: {availableBuilding.Type} at ({availableBuilding.X}, {availableBuilding.Y})");
                DebugConsoleService.Log($"🎯 Found citizen: {citizen?.Name ?? "NOT FOUND"}");
                
                ViewModel.AssignCitizenToBuilding(citizenId, availableBuilding.X, availableBuilding.Y);
                DebugConsoleService.Log($"🎯 Quick-assigned {citizen?.Name ?? $"Citizen {citizenId}"} to {availableBuilding.Type} at ({availableBuilding.X}, {availableBuilding.Y})");
            }
            else
            {
                DebugConsoleService.LogWarning($"⚠️ No available job slots for assignment! Available buildings: {ViewModel.Buildings.Count}, Buildings with capacity: {ViewModel.Buildings.Count(b => b.HasCapacity)}");
            }
        }

        private void AddWorkerToBuilding_Click(object sender, RoutedEventArgs e)
        {
            DebugConsoleService.Log("➕ AddWorkerToBuilding_Click triggered");
            
            if (ViewModel == null)
            {
                DebugConsoleService.LogError("ViewModel is null");
                return;
            }

            if (sender is not Button button)
            {
                DebugConsoleService.LogError("Sender is not a Button");
                return;
            }

            if (button.CommandParameter is not BuildingInfo buildingInfo)
            {
                DebugConsoleService.LogError($"CommandParameter is not BuildingInfo: {button.CommandParameter?.GetType()?.Name ?? "null"}");
                return;
            }

            DebugConsoleService.Log($"➕ Building info: {buildingInfo.Type} at ({buildingInfo.X}, {buildingInfo.Y})");

            var unemployedCitizen = ViewModel.UnemployedCitizens.FirstOrDefault();
            if (unemployedCitizen != null)
            {
                DebugConsoleService.Log($"➕ Found unemployed citizen: {unemployedCitizen.Name} (ID: {unemployedCitizen.Id})");
                
                ViewModel.AssignCitizenToBuilding(unemployedCitizen.Id, buildingInfo.X, buildingInfo.Y);
                DebugConsoleService.Log($"➕ Assigned {unemployedCitizen.Name} to {buildingInfo.Type} at ({buildingInfo.X}, {buildingInfo.Y})");
            }
            else
            {
                DebugConsoleService.LogWarning($"⚠️ No unemployed citizens available! Unemployed count: {ViewModel.UnemployedCitizens.Count}");
            }
        }

        private void ClearBuildingWorkers_Click(object sender, RoutedEventArgs e)
        {
            DebugConsoleService.Log("🧹 ClearBuildingWorkers_Click triggered");
            
            if (ViewModel == null)
            {
                DebugConsoleService.LogError("ViewModel is null");
                return;
            }

            if (sender is not Button button)
            {
                DebugConsoleService.LogError("Sender is not a Button");
                return;
            }

            if (button.CommandParameter is not BuildingInfo buildingInfo)
            {
                DebugConsoleService.LogError($"CommandParameter is not BuildingInfo: {button.CommandParameter?.GetType()?.Name ?? "null"}");
                return;
            }

            DebugConsoleService.Log($"🧹 Building info: {buildingInfo.Type} at ({buildingInfo.X}, {buildingInfo.Y})");

            if (buildingInfo.WorkerIds.Any())
            {
                var workerIds = buildingInfo.WorkerIds.ToList();
                DebugConsoleService.Log($"🧹 Found {workerIds.Count} workers to clear");
                
                foreach (var workerId in workerIds)
                {
                    DebugConsoleService.Log($"🧹 Unassigning worker ID: {workerId}");
                    ViewModel.UnassignCitizenFromJob(workerId);
                }
                DebugConsoleService.Log($"🧹 Cleared all {workerIds.Count} workers from {buildingInfo.Type} at ({buildingInfo.X}, {buildingInfo.Y})");
            }
            else
            {
                DebugConsoleService.LogWarning($"⚠️ No workers to clear from this building. Worker count: {buildingInfo.WorkerIds.Count}");
            }
        }
    }
}
