    using NetworkService.Model;
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Collections.Specialized;
    using System.ComponentModel;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Sockets;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Windows;
    using System.Windows.Data;
    using System.Windows.Input;

    namespace NetworkService.ViewModel
    {

        public class MainWindowViewModel : BaseViewModel
        {

            public ObservableCollection<TemperatureEntity> Entities { get; }


            public ICollectionView EntitiesView { get; }


            private readonly Dictionary<int, List<MeasurementRecord>> _measurementHistory;


            public ObservableCollection<MeasurementRecord> GraphRecords { get; }


            public ObservableCollection<DisplayCell> DisplayCells { get; }


            public ObservableCollection<TypeGroup> TypeGroups { get; }


            public ObservableCollection<Connection> Connections { get; }


            private readonly Dictionary<int, int> _entityCellMap;


            public ICommand AutoArrangeCommand { get; }


            public ObservableCollection<SavedSearch> SavedSearches { get; }

            private SavedSearch _selectedSavedSearch;

            public SavedSearch SelectedSavedSearch
            {
                get => _selectedSavedSearch;
                set
                {
                    if (_selectedSavedSearch != value)
                    {
                        _selectedSavedSearch = value;
                        OnPropertyChanged(nameof(SelectedSavedSearch));
                        ApplySavedSearch(value);
                    }
                }
            }


            public List<EntityType> AvailableTypes { get; }

            private EntityType _selectedType;

            public EntityType SelectedType
            {
                get => _selectedType;
                set
                {
                    if (_selectedType != value)
                    {
                        _selectedType = value;
                        OnPropertyChanged(nameof(SelectedType));
                    }
                }
            }
            public void ToggleRTD()
            {
                var rtd = TypeGroups.FirstOrDefault(t => t.Name == "RTD");
                if (rtd != null)
                    rtd.IsExpanded = !rtd.IsExpanded;
            }

            // F2 – toggle TermoSprega expander
            public void ToggleThermo()
            {
                var thermo = TypeGroups.FirstOrDefault(t => t.Name == "TermoSprega");
                if (thermo != null)
                    thermo.IsExpanded = !thermo.IsExpanded;
            }

            // CTRL+Q – vrati sve entitete iz mreže nazad u listu
            public void ReturnAllToList()
            {
                for (int i = 0; i < DisplayCells.Count; i++)
                {
                    var cell = DisplayCells[i];
                    if (cell.Entity != null)
                    {
                        RemoveEntityFromCell(i);
                    }
                }
            }
            private TemperatureEntity _selectedEntity;

            public TemperatureEntity SelectedEntity
            {
                get => _selectedEntity;
                set
                {
                    if (_selectedEntity != value)
                    {
                        _selectedEntity = value;
                        OnPropertyChanged(nameof(SelectedEntity));

                        if (value != null)
                        {
                            SelectedGraphEntity = value;
                        }
                    }
                }
            }

            private TemperatureEntity _selectedGraphEntity;

            public TemperatureEntity SelectedGraphEntity
            {
                get => _selectedGraphEntity;
                set
                {
                    if (_selectedGraphEntity != value)
                    {
                        _selectedGraphEntity = value;
                        OnPropertyChanged(nameof(SelectedGraphEntity));
                        LoadGraphData();
                    }
                }
            }

            private string _searchTerm;

            public string SearchTerm
            {
                get => _searchTerm;
                set
                {
                    if (_searchTerm != value)
                    {
                        _searchTerm = value;
                        OnPropertyChanged(nameof(SearchTerm));
                        EntitiesView.Refresh();
                    }
                }
            }

            private bool _isSearchByName = true;

            public bool IsSearchByName
            {
                get => _isSearchByName;
                set
                {
                    if (_isSearchByName != value)
                    {
                        _isSearchByName = value;
                        OnPropertyChanged(nameof(IsSearchByName));
                        OnPropertyChanged(nameof(IsSearchByType));
                        EntitiesView.Refresh();
                    }
                }
            }

            public bool IsSearchByType
            {
                get => !IsSearchByName;
                set
                {
                    if (value)
                    {
                        IsSearchByName = false;
                    }
                }
            }


            public ICommand AddEntityCommand { get; }


            public ICommand DeleteEntityCommand { get; }


            public ICommand SaveSearchCommand { get; }


            public ICommand ClearSearchCommand { get; }


            private readonly string _logFilePath;


            private TcpListener _tcpListener;


            public MainWindowViewModel()
            {
                Entities = new ObservableCollection<TemperatureEntity>();
                GraphRecords = new ObservableCollection<MeasurementRecord>();

                DisplayCells = new ObservableCollection<DisplayCell>();
                TypeGroups = new ObservableCollection<TypeGroup>();
                Connections = new ObservableCollection<Connection>();
                _entityCellMap = new Dictionary<int, int>();

                SavedSearches = new ObservableCollection<SavedSearch>();
                _measurementHistory = new Dictionary<int, List<MeasurementRecord>>();


                AvailableTypes = new List<EntityType>
        {
            new EntityType { Name = "RTD", ImagePath = "Images/rtd.png" },
            new EntityType { Name = "TermoSprega", ImagePath = "Images/termosprega.png" }
        };
                SelectedType = AvailableTypes.First();


                for (int i = 0; i < 3; i++)
                {
                    var type = AvailableTypes[i % AvailableTypes.Count];
                    var ent = new TemperatureEntity
                    {
                        Id = i,
                        Name = $"{type.Name}_{i}",
                        Type = type,
                        Value = 300
                    };
                    Entities.Add(ent);
                    _measurementHistory[ent.Id] = new List<MeasurementRecord>();
                }


                for (int i = 0; i < 12; i++)
                {
                    DisplayCells.Add(new DisplayCell { Index = i, Entity = null });
                }


                foreach (var ent in Entities)
                {
                    _entityCellMap[ent.Id] = -1;
                }


                foreach (var type in AvailableTypes)
                {
                    TypeGroups.Add(new TypeGroup (type.Name));
                }
                UpdateTypeGroups();

                EntitiesView = CollectionViewSource.GetDefaultView(Entities);
                EntitiesView.Filter = FilterEntities;

                AddEntityCommand = new RelayCommand(_ => AddEntity(), _ => SelectedType != null);


                DeleteEntityCommand = new RelayCommand(
                    obj => DeleteEntity(obj as TemperatureEntity),
                    _ => true
                );

                SaveSearchCommand = new RelayCommand(_ => SaveSearch(), _ => !string.IsNullOrWhiteSpace(SearchTerm));
                ClearSearchCommand = new RelayCommand(_ => ClearSearch());
                AutoArrangeCommand = new RelayCommand(_ => AutoArrange());

                SelectedGraphEntity = Entities.FirstOrDefault();


                _logFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "measurement_log.txt");


                createListener();
            }

            private bool FilterEntities(object obj)
            {
                if (obj is TemperatureEntity ent)
                {
                    if (string.IsNullOrWhiteSpace(SearchTerm))
                        return true;
                    if (IsSearchByName)
                        return ent.Name?.IndexOf(SearchTerm, StringComparison.OrdinalIgnoreCase) >= 0;
                    else
                        return ent.Type?.Name?.IndexOf(SearchTerm, StringComparison.OrdinalIgnoreCase) >= 0;
                }
                return false;
            }


            private void ApplySavedSearch(SavedSearch saved)
            {
                if (saved == null) return;

                IsSearchByName = saved.SearchByName;
                SearchTerm = saved.Term;
            }


            public void SaveSearch()
            {
                if (string.IsNullOrWhiteSpace(SearchTerm)) return;

                bool exists = SavedSearches.Any(s => string.Equals(s.Term, SearchTerm, StringComparison.OrdinalIgnoreCase)
                                                     && s.SearchByName == IsSearchByName);
                if (exists) return;
                var newSearch = new SavedSearch
                {
                    Term = SearchTerm,
                    SearchByName = IsSearchByName
                };
                SavedSearches.Add(newSearch);
            }


            public void ClearSearch()
            {
                SearchTerm = string.Empty;
                _selectedSavedSearch = null;
                OnPropertyChanged(nameof(SelectedSavedSearch));
                EntitiesView.Refresh();
            }


            public int GetCellIndexForEntity(int id)
            {
                return _entityCellMap.TryGetValue(id, out int idx) ? idx : -1;
            }


            public void UpdateTypeGroups()
            {
                foreach (var group in TypeGroups)
                {
                    group.Entities.Clear();
                }
                foreach (var ent in Entities)
                {

                    if (_entityCellMap.TryGetValue(ent.Id, out int cellIndex) && cellIndex == -1)
                    {
                        var group = TypeGroups.FirstOrDefault(g => g.Name == ent.Type.Name);
                        group?.Entities.Add(ent);
                    }
                }
            }


            public void AssignEntityToCell(TemperatureEntity entity, int cellIndex)
            {
                if (entity == null) return;

                if (_entityCellMap.TryGetValue(entity.Id, out int currentCell) && currentCell >= 0)
                {
                    DisplayCells[currentCell].Entity = null;
                }

                var existing = DisplayCells[cellIndex].Entity;
                if (existing != null)
                {
                    _entityCellMap[existing.Id] = -1;
                }

                DisplayCells[cellIndex].Entity = entity;
                _entityCellMap[entity.Id] = cellIndex;
                UpdateTypeGroups();
            }


            public void RemoveEntityFromCell(int cellIndex)
            {
                if (cellIndex < 0 || cellIndex >= DisplayCells.Count) return;
                var ent = DisplayCells[cellIndex].Entity;
                if (ent != null)
                {
                    DisplayCells[cellIndex].Entity = null;
                    _entityCellMap[ent.Id] = -1;

                    ClearConnectionsForEntity(ent.Id);
                    UpdateTypeGroups();
                }
            }


            public void UnplaceEntity(TemperatureEntity entity)
            {
                if (entity == null) return;
                if (_entityCellMap.TryGetValue(entity.Id, out int cellIndex) && cellIndex >= 0)
                {
                    DisplayCells[cellIndex].Entity = null;
                    _entityCellMap[entity.Id] = -1;
                    ClearConnectionsForEntity(entity.Id);
                    UpdateTypeGroups();
                }
            }


            public void AutoArrange()
            {

                var unplaced = Entities.Where(e => _entityCellMap[e.Id] == -1).ToList();

                var freeCells = DisplayCells.Select((cell, idx) => new { cell, idx })
                                            .Where(p => p.cell.Entity == null)
                                            .Select(p => p.idx)
                                            .ToList();
                int count = Math.Min(unplaced.Count, freeCells.Count);
                for (int i = 0; i < count; i++)
                {
                    AssignEntityToCell(unplaced[i], freeCells[i]);
                }
            }


            public void AddConnection(int id1, int id2)
            {
                if (id1 == id2) return;
                var conn = new Connection(id1, id2);
                if (!Connections.Contains(conn))
                {
                    Connections.Add(conn);
                }
            }


            public void ClearConnectionsForEntity(int id)
            {
                var toRemove = Connections.Where(c => c.Id1 == id || c.Id2 == id).ToList();
                foreach (var c in toRemove)
                {
                    Connections.Remove(c);
                }
            }




            public void AddEntity()
            {
                int newId = Entities.Count == 0 ? 0 : Entities.Max(e => e.Id) + 1;
                var ent = new TemperatureEntity
                {
                    Id = newId,
                    Name = $"{SelectedType.Name}_{newId}",
                    Type = SelectedType,
                    Value = 300
                };
                Entities.Add(ent);
                _measurementHistory[ent.Id] = new List<MeasurementRecord>();
                _entityCellMap[ent.Id] = -1;
                UpdateTypeGroups();
                EntitiesView.Refresh();
                RestartSimulator();

                MessageBox.Show($"Entity {ent.Name} added successfully.", "Add Entity", MessageBoxButton.OK, MessageBoxImage.Information);
            }




            public void DeleteEntity(TemperatureEntity entity)
            {
                if (entity == null) return;
                if (MessageBox.Show($"Are you sure you want to delete {entity.Name}?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                {
                    return;
                }
                Entities.Remove(entity);
                _measurementHistory.Remove(entity.Id);
                EntitiesView.Refresh();
                if (SelectedGraphEntity != null && SelectedGraphEntity.Id == entity.Id)
                {
                    SelectedGraphEntity = Entities.FirstOrDefault();
                }

                if (_entityCellMap.ContainsKey(entity.Id))
                {
                    int cellIndex = _entityCellMap[entity.Id];
                    if (cellIndex >= 0 && cellIndex < DisplayCells.Count)
                    {
                        DisplayCells[cellIndex].Entity = null;
                    }
                    _entityCellMap.Remove(entity.Id);
                }
                ClearConnectionsForEntity(entity.Id);
                UpdateTypeGroups();
                RestartSimulator();

                MessageBox.Show($"Entity {entity.Name} deleted successfully.", "Delete Entity", MessageBoxButton.OK, MessageBoxImage.Information);
            }


            public void LoadGraphData()
            {
                GraphRecords.Clear();
                if (SelectedGraphEntity == null)
                    return;
                if (_measurementHistory.TryGetValue(SelectedGraphEntity.Id, out var history))
                {
                    foreach (var rec in history.Skip(Math.Max(0, history.Count - 5)))
                    {
                        GraphRecords.Add(new MeasurementRecord { Timestamp = rec.Timestamp, Value = rec.Value });
                    }
                }
            }


            private void HandleUpdateMessage(string message)
            {
                try
                {
                    var parts = message.Split(':');
                    if (parts.Length != 2) return;
                    string entityToken = parts[0].Trim();
                    string valueString = parts[1].Trim();
                    if (!entityToken.StartsWith("Entitet_", StringComparison.OrdinalIgnoreCase)) return;
                    if (!int.TryParse(entityToken.Substring("Entitet_".Length), out int index)) return;

                    if (!double.TryParse(valueString, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double value)) return;
                    if (index < 0 || index >= Entities.Count) return;
                    var ent = Entities[index];
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        ent.Value = value;
                    });
                    if (!_measurementHistory.TryGetValue(ent.Id, out var list))
                    {
                        list = new List<MeasurementRecord>();
                        _measurementHistory[ent.Id] = list;
                    }
                    list.Add(new MeasurementRecord { Timestamp = DateTime.Now, Value = value });
                    if (list.Count > 5)
                        list.RemoveAt(0);
                    AppendToLog(ent.Id, value);
                    if (SelectedGraphEntity != null && SelectedGraphEntity.Id == ent.Id)
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            LoadGraphData();
                        });
                    }
                }
                catch
                {

                }
            }


            private void AppendToLog(int id, double value)
            {
                try
                {
                    string line = $"{DateTime.Now:o};{id};{value.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
                    File.AppendAllText(_logFilePath, line + Environment.NewLine);
                }
                catch
                {

                }
            }


            private void createListener()
            {
                _tcpListener = new TcpListener(IPAddress.Any, 25675);
                _tcpListener.Start();
                var thread = new Thread(() =>
                {
                    while (true)
                    {
                        TcpClient client;
                        try
                        {
                            client = _tcpListener.AcceptTcpClient();
                        }
                        catch
                        {
                            break;
                        }
                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            using (client)
                            {
                                try
                                {
                                    NetworkStream stream = client.GetStream();
                                    byte[] buffer = new byte[1024];
                                    int count = stream.Read(buffer, 0, buffer.Length);
                                    string incoming = Encoding.ASCII.GetString(buffer, 0, count);
                                    if (incoming.Equals("Need object count"))
                                    {
                                        string response = Entities.Count.ToString();
                                        byte[] data = Encoding.ASCII.GetBytes(response);
                                        stream.Write(data, 0, data.Length);
                                    }
                                    else
                                    {
                                        HandleUpdateMessage(incoming);
                                    }
                                }
                                catch
                                {

                                }
                            }
                        });
                    }
                });
                thread.IsBackground = true;
                thread.Start();
            }


            private void RestartSimulator()
            {
                try
                {
                    foreach (var proc in Process.GetProcessesByName("MeteringSimulator"))
                    {
                        try
                        {
                            proc.Kill();
                        }
                        catch { }
                    }
                    string exeName = "MeteringSimulator.exe";
                    string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    string candidate = Path.Combine(baseDir, exeName);
                    if (!File.Exists(candidate))
                    {
                        candidate = Path.Combine(baseDir, "..", "MeteringSimulator", "bin", "Debug", exeName);
                    }
                    if (File.Exists(candidate))
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = candidate,
                            UseShellExecute = true
                        });
                    }
                }
                catch
                {

                }
            }
        }
    }