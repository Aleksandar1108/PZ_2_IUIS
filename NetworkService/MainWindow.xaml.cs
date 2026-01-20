using NetworkService.ViewModel;
using NetworkService.Model;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NetworkService
{
    public partial class MainWindow : Window
    {
        private DisplayCell _pendingLinkCell;
        private bool _isMouseDown;
        private Point _mouseDownPos;
        private DisplayCell _dragCell;
        private FrameworkElement _dragCellRoot;

        private bool _listDragMonitoring;
        private Point _listDragStart;

        private ConnectionsAdorner _connectionsAdorner;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            var vm = DataContext as MainWindowViewModel;
            if (vm == null) return;

            vm.GraphRecords.CollectionChanged += (_, __) => DrawGraph();
            DrawGraph();

            vm.Connections.CollectionChanged += (_, __) => RedrawConnections();

            foreach (var cell in vm.DisplayCells)
            {
                cell.PropertyChanged += (s, args) =>
                {
                    if (args.PropertyName == nameof(DisplayCell.Entity))
                        RedrawConnections();
                };
            }

            if (DisplayGrid != null)
            {
                DisplayGrid.SizeChanged += (_, __) => RedrawConnections();
                DisplayGrid.LayoutUpdated += (_, __) => RedrawConnections();

                DisplayGrid.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(Global_PreviewMouseLeftButtonDown), true);
                DisplayGrid.AddHandler(UIElement.MouseMoveEvent, new MouseEventHandler(Global_MouseMove), true);
                DisplayGrid.AddHandler(UIElement.MouseLeftButtonUpEvent, new MouseButtonEventHandler(Global_MouseLeftButtonUp), true);
            }

            var adornerLayer = AdornerLayer.GetAdornerLayer(DisplayGrid);
            if (adornerLayer != null)
            {
                _connectionsAdorner = new ConnectionsAdorner(DisplayGrid, GetConnectionPoints);
                adornerLayer.Add(_connectionsAdorner);
            }

            RedrawConnections();
        }

        private void DrawGraph()
        {
            var vm = DataContext as MainWindowViewModel;
            if (vm == null) return;

            ChartCanvas.Children.Clear();

            double padL = 30, padR = 10, padT = 20, padB = 30;
            double w = ChartCanvas.ActualWidth > 0 ? ChartCanvas.ActualWidth : 400;
            double h = ChartCanvas.ActualHeight > 0 ? ChartCanvas.ActualHeight : 200;

            var xAxis = new Line { X1 = padL, Y1 = h - padB, X2 = w - padR, Y2 = h - padB, Stroke = Brushes.Black, StrokeThickness = 1 };
            var yAxis = new Line { X1 = padL, Y1 = padT, X2 = padL, Y2 = h - padB, Stroke = Brushes.Black, StrokeThickness = 1 };
            ChartCanvas.Children.Add(xAxis);
            ChartCanvas.Children.Add(yAxis);

            if (vm.GraphRecords.Count == 0) return;

            int n = vm.GraphRecords.Count;
            double plotW = (w - padL - padR);
            double plotH = (h - padT - padB);
            double barW = Math.Max(6, plotW / (n * 1.5));

            double minV = vm.GraphRecords.Min(r => (double)r.Value);
            double maxV = vm.GraphRecords.Max(r => (double)r.Value);
            if (Math.Abs(maxV - minV) < 1e-8) { maxV += 1; minV -= 1; }

            double axisMin = 0, axisMax = 500, step = 50;
            for (double val = axisMin; val <= axisMax; val += step)
            {
                double t = (val - axisMin) / (axisMax - axisMin);
                double y = padT + (1 - t) * plotH;

                var tick = new Line { X1 = padL - 5, Y1 = y, X2 = padL, Y2 = y, Stroke = Brushes.Black, StrokeThickness = 1 };
                ChartCanvas.Children.Add(tick);

                var label = new TextBlock { Text = $"{val}°C", FontSize = 10 };
                Canvas.SetLeft(label, 0);
                Canvas.SetTop(label, y - 8);
                ChartCanvas.Children.Add(label);
            }

            for (int i = 0; i < n; i++)
            {
                var rec = vm.GraphRecords[i];
                double t = ((double)rec.Value - minV) / (maxV - minV);
                double x = padL + i * (plotW / n) + (plotW / n - barW) / 2.0;
                double y = padT + (1 - t) * plotH;
                double barH = (h - padB) - y;

                var brush = (rec.Value >= 250 && rec.Value <= 350) ? Brushes.Green : Brushes.Red;
                var rect = new Rectangle { Width = barW, Height = Math.Max(2, barH), Fill = brush };
                Canvas.SetLeft(rect, x);
                Canvas.SetTop(rect, y);
                ChartCanvas.Children.Add(rect);
            }
        }

        private void RedrawConnections()
        {
            _connectionsAdorner?.InvalidateVisual();
        }

        private IEnumerable<(Point A, Point B)> GetConnectionPoints()
        {
            var vm = DataContext as MainWindowViewModel;
            if (vm == null) yield break;

            foreach (var conn in vm.Connections)
            {
                int idx1 = vm.GetCellIndexForEntity(conn.Id1);
                int idx2 = vm.GetCellIndexForEntity(conn.Id2);
                if (idx1 < 0 || idx2 < 0) continue;

                var cp1 = DisplayGrid.ItemContainerGenerator.ContainerFromIndex(idx1) as ContentPresenter;
                var cp2 = DisplayGrid.ItemContainerGenerator.ContainerFromIndex(idx2) as ContentPresenter;
                if (cp1 == null || cp2 == null) continue;

                var r1 = FindVisualChild<Grid>(cp1);
                var r2 = FindVisualChild<Grid>(cp2);
                if (r1 == null || r2 == null) continue;

                var p1 = r1.TranslatePoint(new Point(r1.ActualWidth / 2, r1.ActualHeight / 2), DisplayGrid);
                var p2 = r2.TranslatePoint(new Point(r2.ActualWidth / 2, r2.ActualHeight / 2), DisplayGrid);

                yield return (p1, p2);
            }
        }

        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T correctlyTyped)
                    return correctlyTyped;
                var desc = FindVisualChild<T>(child);
                if (desc != null) return desc;
            }
            return null;
        }

        private void Global_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!TryGetCellFromSource(e.OriginalSource, out var cell, out var root))
                return;

            bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;

            if (ctrl)
            {
                if (cell?.Entity == null)
                {
                    if (_pendingLinkCell != null && _pendingLinkCell.Entity != null)
                    {
                        var vm = DataContext as MainWindowViewModel;
                        vm?.ClearConnectionsForEntity(_pendingLinkCell.Entity.Id);
                        RedrawConnections();
                    }
                    _pendingLinkCell = null;
                    e.Handled = true;
                    return;
                }

                if (_pendingLinkCell == null)
                {
                    _pendingLinkCell = cell;
                }
                else
                {
                    if (_pendingLinkCell != cell && _pendingLinkCell.Entity != null)
                    {
                        var vm = DataContext as MainWindowViewModel;
                        vm?.AddConnection(_pendingLinkCell.Entity.Id, cell.Entity.Id);
                        RedrawConnections();
                    }
                    _pendingLinkCell = null;
                }

                e.Handled = true;
            }
            else
            {
                if (cell?.Entity != null)
                {
                    _isMouseDown = true;
                    _mouseDownPos = e.GetPosition(null);
                    _dragCell = cell;
                    _dragCellRoot = root;
                }
            }
        }

        private void Global_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isMouseDown || e.LeftButton != MouseButtonState.Pressed || _dragCell == null || _dragCellRoot == null)
                return;

            var cur = e.GetPosition(null);
            var diff = cur - _mouseDownPos;
            if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;

            _isMouseDown = false;
            DragDrop.DoDragDrop(_dragCellRoot, _dragCell.Entity, DragDropEffects.Move);
            _dragCell = null;
            _dragCellRoot = null;
        }

        private void Global_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _isMouseDown = false;
            _dragCell = null;
            _dragCellRoot = null;
        }

        private bool TryGetCellFromSource(object src, out DisplayCell cell, out FrameworkElement cellRoot)
        {
            cell = null;
            cellRoot = null;
            if (src is DependencyObject d)
            {
                while (d != null)
                {
                    if (d is FrameworkElement fe)
                    {
                        if (fe.Name == "CellRoot")
                        {
                            cell = fe.Tag as DisplayCell ?? fe.DataContext as DisplayCell;
                            cellRoot = fe;
                            return cell != null;
                        }
                    }
                    d = VisualTreeHelper.GetParent(d);
                }
            }
            return false;
        }

        private bool GetCellFromPoint(Point pOnDisplayGrid, out DisplayCell cell, out FrameworkElement cellRoot)
        {
            cell = null;
            cellRoot = null;
            if (DisplayGrid == null) return false;

            var hitResult = VisualTreeHelper.HitTest(DisplayGrid, pOnDisplayGrid);
            DependencyObject d = hitResult?.VisualHit;
            while (d != null)
            {
                if (d is FrameworkElement fe && fe.Name == "CellRoot")
                {
                    cellRoot = fe;
                    cell = fe.Tag as DisplayCell ?? fe.DataContext as DisplayCell;
                    return cell != null;
                }
                d = VisualTreeHelper.GetParent(d);
            }
            return false;
        }

        private void Cell_Drop(object sender, DragEventArgs e)
        {
            var fe = sender as FrameworkElement;
            if (fe == null) return;
            var cell = fe.Tag as DisplayCell ?? fe.DataContext as DisplayCell;
            if (cell == null) return;

            var entity = e.Data.GetData(typeof(TemperatureEntity)) as TemperatureEntity;
            if (entity == null) return;

            var vm = DataContext as MainWindowViewModel;
            vm?.AssignEntityToCell(entity, cell.Index);
            RedrawConnections();
        }

        private void Cell_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetData(typeof(TemperatureEntity)) != null)
                e.Effects = DragDropEffects.Move;
            e.Handled = true;
        }

        private void DisplayGrid_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetData(typeof(TemperatureEntity)) != null)
            {
                e.Effects = DragDropEffects.Move;
                e.Handled = true;
            }
        }

        private void DisplayGrid_Drop(object sender, DragEventArgs e)
        {
            var entity = e.Data.GetData(typeof(TemperatureEntity)) as TemperatureEntity;
            if (entity == null) return;

            Point p = e.GetPosition(DisplayGrid);
            if (GetCellFromPoint(p, out var cell, out _))
            {
                var vm = DataContext as MainWindowViewModel;
                vm?.AssignEntityToCell(entity, cell.Index);
                RedrawConnections();
            }
            e.Handled = true;
        }

        private void EntityList_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetData(typeof(TemperatureEntity)) != null)
                e.Effects = DragDropEffects.Move;
            e.Handled = true;
        }

        private void EntityList_Drop(object sender, DragEventArgs e)
        {
            var entity = e.Data.GetData(typeof(TemperatureEntity)) as TemperatureEntity;
            if (entity == null) return;

            var vm = DataContext as MainWindowViewModel;
            if (vm == null) return;

            int cellIndex = vm.GetCellIndexForEntity(entity.Id);
            if (cellIndex >= 0)
                vm.RemoveEntityFromCell(cellIndex);

            RedrawConnections();
        }

        private void EntityItem_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _listDragMonitoring = true;
            _listDragStart = e.GetPosition(null);
        }

        private void EntityItem_MouseMove(object sender, MouseEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is TemperatureEntity entity)
            {
                if (e.LeftButton == MouseButtonState.Pressed)
                {
                    var pos = e.GetPosition(null);
                    if (!_listDragMonitoring) { _listDragMonitoring = true; _listDragStart = pos; }

                    var dx = Math.Abs(pos.X - _listDragStart.X);
                    var dy = Math.Abs(pos.Y - _listDragStart.Y);
                    if (dx >= SystemParameters.MinimumHorizontalDragDistance ||
                        dy >= SystemParameters.MinimumVerticalDragDistance)
                    {
                        _listDragMonitoring = false;
                        DragDrop.DoDragDrop(fe, entity, DragDropEffects.Move);
                    }
                }
                else
                {
                    _listDragMonitoring = false;
                }
            }
        }
        private void ValueTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string text = ValueTextBox.Text;
            if (string.IsNullOrEmpty(text))
            {
                ErrorMessage.Visibility = Visibility.Collapsed;
                return;
            }

          
            if (text.All(c => c == ' '))
            {
                ErrorMessage.Visibility = Visibility.Visible;
                return;
            }


            if (text.Contains("+") || text.Contains("-") || text.Contains("*") || text.Contains("/") || text.Contains("=") || text.Contains(",") || text.Contains(".") || text.Contains(";") || text.Contains(":") || text.Contains("!") || text.Contains("?") || text.Contains("$") || text.Contains("%") || text.Contains("^") || text.Contains("&") || text.Contains("#") || text.Contains("(") || text.Contains(")") || text.Contains("|") || text.Contains("[") || text.Contains("]") || text.Contains("{") || text.Contains("}") || text.Contains("<") || text.Contains(">") || text.Contains("@"))

            {
                ErrorMessage.Visibility = Visibility.Visible;
                return;
            }

            
            if (int.TryParse(text, out int broj))
            {
                if (broj < 0)
                {
                    ErrorMessage.Visibility = Visibility.Visible;
                    return;
                }
            }

          
            ErrorMessage.Visibility = Visibility.Collapsed;
        }

        private void Cell_Click(object sender, MouseButtonEventArgs e) { }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            var vm = DataContext as MainWindowViewModel;

            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                Key key = (e.Key == Key.System ? e.SystemKey : e.Key);

                
                if (key == Key.G)
                {
                    MainTabControl.SelectedIndex = 1; 
                    e.Handled = true;
                }
                else if (key == Key.E)
                {
                    MainTabControl.SelectedIndex = 0; 
                    e.Handled = true;
                }
                else if (key == Key.A)
                {
                    vm?.AutoArrange();
                    e.Handled = true;
                }
                else if (key == Key.Q)
                {
                    vm?.ReturnAllToList();
                    e.Handled = true;
                }
            }
        }
    }
}
