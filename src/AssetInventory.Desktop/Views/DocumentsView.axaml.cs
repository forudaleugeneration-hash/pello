using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AssetInventory.Desktop.ViewModels;

namespace AssetInventory.Desktop.Views;

public partial class DocumentsView : UserControl
{
    private const double HoldDurationSeconds = 1.6;

    private enum HoldAction
    {
        None,
        WriteOff,
        Replace
    }

    private readonly DispatcherTimer _holdTimer;
    private DateTime _holdStartUtc;
    private ComponentUnitItem? _holdingUnit;
    private HoldAction _activeHoldAction = HoldAction.None;
    private Border? _activeHoldFill;
    private bool _actionTriggeredForHold;
    private bool _isDialogOpen;

    public DocumentsView()
    {
        InitializeComponent();
        Loaded += OnLoaded;

        _holdTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(30)
        };
        _holdTimer.Tick += OnHoldTimerTick;

        AddHandler(KeyDownEvent, OnViewKeyDown, handledEventsToo: true);
        AddHandler(KeyUpEvent, OnViewKeyUp, handledEventsToo: true);
        LostFocus += (_, _) => CancelHold();
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (DataContext is InventoryDashboardViewModel dashboard)
            DataContext = new DocumentsViewModel(dashboard);
        else if (DataContext is MainWindowViewModel mainVm)
            DataContext = mainVm.TemplatesVm;
        else
            DataContext ??= new DocumentsViewModel(new InventoryDashboardViewModel());
    }

    private DocumentsViewModel? ResolveVm() => DataContext as DocumentsViewModel;

    private void OnViewKeyDown(object? sender, KeyEventArgs e)
    {
        if (_isDialogOpen) return;
        var vm = ResolveVm();
        if (vm is null) return;

        var unit = vm.Dashboard.SelectedComponentUnit;
        if (unit is null)
        {
            CancelHold();
            return;
        }

        var hasModifiers = e.KeyModifiers.HasFlag(KeyModifiers.Shift) &&
                           e.KeyModifiers.HasFlag(KeyModifiers.Alt);
        if (!hasModifiers)
            return;

        var action = e.Key switch
        {
            Key.Delete => HoldAction.WriteOff,
            Key.R => HoldAction.Replace,
            _ => HoldAction.None
        };

        if (action == HoldAction.None)
            return;

        if (action == HoldAction.WriteOff && unit.IsWrittenOff)
            return;

        e.Handled = true;

        if (_holdingUnit == unit && _activeHoldAction == action && _holdTimer.IsEnabled)
            return;

        BeginHold(unit, action);
    }

    private void OnViewKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.Delete or Key.R or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt)
            CancelHold();
    }

    private void BeginHold(ComponentUnitItem unit, HoldAction action)
    {
        CancelHold();

        _holdingUnit = unit;
        _activeHoldAction = action;
        _holdStartUtc = DateTime.UtcNow;
        _actionTriggeredForHold = false;
        _activeHoldFill = FindHoldFillForUnit(unit);

        unit.HoldGradientBrush = action == HoldAction.Replace
            ? new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
                GradientStops =
                [
                    new GradientStop(Color.Parse("#44D1FAE5"), 0.0),
                    new GradientStop(Color.Parse("#5534D399"), 0.55),
                    new GradientStop(Color.Parse("#66059669"), 1.0)
                ]
            }
            : new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
                GradientStops =
                [
                    new GradientStop(Color.Parse("#44FEE2E2"), 0.0),
                    new GradientStop(Color.Parse("#55FCA5A5"), 0.55),
                    new GradientStop(Color.Parse("#66EF4444"), 1.0)
                ]
            };

        UpdateHoldFill(unit, 0);
        _holdTimer.Start();
    }

    private void OnHoldTimerTick(object? sender, EventArgs e)
    {
        if (_holdingUnit is null || ResolveVm() is not { } vm)
        {
            CancelHold();
            return;
        }

        var elapsed = (DateTime.UtcNow - _holdStartUtc).TotalSeconds;
        var progress = Math.Clamp(elapsed / HoldDurationSeconds, 0.0, 1.0);
        UpdateHoldFill(_holdingUnit, progress);

        if (progress >= 1.0 && !_actionTriggeredForHold)
        {
            _actionTriggeredForHold = true;
            var unit = _holdingUnit;
            var action = _activeHoldAction;
            CancelHold();
            _ = HandleHoldCompletedAsync(vm.Dashboard, unit, action);
        }
    }

    private async Task HandleHoldCompletedAsync(InventoryDashboardViewModel dashboard, ComponentUnitItem unit, HoldAction action)
    {
        var ownerWindow = TopLevel.GetTopLevel(this) as Window;
        if (ownerWindow is null) return;

        _isDialogOpen = true;
        try
        {
            if (action == HoldAction.WriteOff)
            {
                var password = await PromptPasswordAsync(ownerWindow, $"Списание комплектующего {unit.InventoryNumber}", "Введите пароль (1111) для списания:");
                if (password is null) return;
                if (password != "1111")
                {
                    dashboard.ModelStatusMessage = "Неверный пароль (ожидается: 1111). Списание отменено.";
                    return;
                }
                dashboard.WriteOffComponentUnitCommand.Execute(unit);
            }
            else if (action == HoldAction.Replace)
            {
                var candidates = GetCompatibleCandidates(dashboard, unit);
                if (candidates.Count == 0)
                {
                    dashboard.ModelStatusMessage = $"Нет свободных совместимых единиц на складе для замены {unit.InventoryNumber}.";
                    return;
                }

                var result = await PromptReplaceAsync(ownerWindow, unit, candidates);
                if (result is null) return;

                if (!dashboard.TryReplaceComponentUnit(unit, result.Value.Candidate, result.Value.Password, out var error))
                    dashboard.ModelStatusMessage = error;
            }
        }
        finally
        {
            _isDialogOpen = false;
        }
    }

    private static List<ComponentUnitItem> GetCompatibleCandidates(InventoryDashboardViewModel dashboard, ComponentUnitItem target)
    {
        var compGroup = dashboard.TemplateGroups.FirstOrDefault(g => g.CategoryName == "Комплектующее");
        if (compGroup is null) return [];

        return compGroup.Templates
            .Where(t => string.Equals(t.Code, target.ComponentCode, StringComparison.OrdinalIgnoreCase))
            .SelectMany(t => t.ModelEntries)
            .SelectMany(m => m.PhysicalUnits)
            .Where(u => u.IsFree && !ReferenceEquals(u, target))
            .ToList();
    }

    private static async Task<string?> PromptPasswordAsync(Window owner, string title, string prompt)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 380,
            Height = 175,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };

        var input = new TextBox { PasswordChar = '•', Watermark = "Пароль" };
        var okBtn = new Button { Content = "Подтвердить", IsDefault = true };
        var cancelBtn = new Button { Content = "Отмена", IsCancel = true };
        string? result = null;

        okBtn.Click += (_, _) => { result = input.Text ?? string.Empty; dialog.Close(); };
        cancelBtn.Click += (_, _) => { result = null; dialog.Close(); };

        dialog.Content = new StackPanel
        {
            Margin = new Thickness(16),
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = prompt, TextWrapping = TextWrapping.Wrap },
                input,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { cancelBtn, okBtn }
                }
            }
        };

        await dialog.ShowDialog(owner);
        return result;
    }

    private static async Task<(ComponentUnitItem Candidate, string Password)?> PromptReplaceAsync(
        Window owner,
        ComponentUnitItem target,
        List<ComponentUnitItem> candidates)
    {
        var dialog = new Window
        {
            Title = $"Замена {target.InventoryNumber} ({target.ComponentCode})",
            Width = 480,
            Height = 230,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };

        var combo = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = candidates,
            SelectedItem = candidates.FirstOrDefault(),
            ItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<ComponentUnitItem>((item, _) =>
                new TextBlock { Text = item is null ? string.Empty : $"{item.InventoryNumber} — {item.ModelTitle}" })
        };

        var passwordBox = new TextBox { PasswordChar = '•', Watermark = "Пароль (1111)" };
        var okBtn = new Button { Content = "Заменить", IsDefault = true };
        var cancelBtn = new Button { Content = "Отмена", IsCancel = true };
        (ComponentUnitItem, string)? result = null;

        okBtn.Click += (_, _) =>
        {
            if (combo.SelectedItem is ComponentUnitItem candidate)
                result = (candidate, passwordBox.Text ?? string.Empty);
            dialog.Close();
        };
        cancelBtn.Click += (_, _) => { result = null; dialog.Close(); };

        dialog.Content = new StackPanel
        {
            Margin = new Thickness(16),
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = $"Текущая модель: {target.ModelTitle}", TextWrapping = TextWrapping.Wrap },
                combo,
                passwordBox,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { cancelBtn, okBtn }
                }
            }
        };

        await dialog.ShowDialog(owner);
        return result;
    }

    private void UpdateHoldFill(ComponentUnitItem unit, double progress)
    {
        unit.HoldProgress = progress;
        _activeHoldFill ??= FindHoldFillForUnit(unit);
        if (_activeHoldFill is null) return;

        _activeHoldFill.Opacity = progress > 0 ? 1.0 : 0.0;
        if (_activeHoldFill.RenderTransform is ScaleTransform scale)
        {
            scale.ScaleX = progress;
            scale.ScaleY = 1.0;
        }
        else
        {
            _activeHoldFill.RenderTransformOrigin = new RelativePoint(0, 0.5, RelativeUnit.Relative);
            _activeHoldFill.RenderTransform = new ScaleTransform(progress, 1.0);
        }
    }

    private void CancelHold()
    {
        _holdTimer.Stop();
        if (_holdingUnit is not null)
        {
            UpdateHoldFill(_holdingUnit, 0);
            _holdingUnit.HoldGradientBrush = null;
        }
        _activeHoldFill = null;
        _holdingUnit = null;
        _activeHoldAction = HoldAction.None;
        _actionTriggeredForHold = false;
    }

    private Border? FindHoldFillForUnit(ComponentUnitItem unit)
    {
        foreach (var visual in this.GetVisualDescendants())
        {
            if (visual is Border border &&
                border.Name == "ComponentHoldFill" &&
                ReferenceEquals(border.DataContext, unit))
            {
                return border;
            }
        }
        return null;
    }
}