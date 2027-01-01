using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AssetInventory.Desktop.ViewModels;

namespace AssetInventory.Desktop.Views;

public partial class EquipmentView : UserControl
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
    private EquipmentUnitDetail? _holdingUnit;
    private HoldAction _activeHoldAction = HoldAction.None;
    private Border? _activeHoldBorder;
    private bool _actionTriggeredForHold;

    public EquipmentView()
    {
        InitializeComponent();

        _holdTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(30)
        };
        _holdTimer.Tick += OnHoldTimerTick;

        AddHandler(KeyDownEvent, OnViewKeyDown, handledEventsToo: true);
        AddHandler(KeyUpEvent, OnViewKeyUp, handledEventsToo: true);
        LostFocus += (_, _) => CancelHold();
    }

    private void OnViewKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not EquipmentViewModel vm)
            return;

        if (vm.Dashboard.IsWriteOffOverlayOpen || vm.Dashboard.IsReplaceOverlayOpen)
            return;

        var unit = vm.Dashboard.SelectedEquipmentUnit;
        if (unit is null || unit.IsWriteOffApproved)
        {
            CancelHold();
            return;
        }

        var hasModifiers = e.KeyModifiers.HasFlag(KeyModifiers.Shift) &&
                           e.KeyModifiers.HasFlag(KeyModifiers.Alt);
        if (!hasModifiers)
            return;

        HoldAction action = e.Key switch
        {
            Key.Delete => HoldAction.WriteOff,
            Key.R => HoldAction.Replace,
            _ => HoldAction.None
        };

        if (action == HoldAction.None)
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

    private void BeginHold(EquipmentUnitDetail unit, HoldAction action)
    {
        CancelHold();

        _holdingUnit = unit;
        _activeHoldAction = action;
        _holdStartUtc = DateTime.UtcNow;
        _actionTriggeredForHold = false;
        _activeHoldBorder = FindHoldBorderForUnit(unit);

        ApplyHoldGradient(action);
        UpdateHoldFill(0);
        _holdTimer.Start();
    }

    private void OnHoldTimerTick(object? sender, EventArgs e)
    {
        if (_holdingUnit is null || DataContext is not EquipmentViewModel vm)
        {
            CancelHold();
            return;
        }

        var elapsed = (DateTime.UtcNow - _holdStartUtc).TotalSeconds;
        var progress = Math.Clamp(elapsed / HoldDurationSeconds, 0.0, 1.0);

        UpdateHoldFill(progress);

        if (progress >= 1.0 && !_actionTriggeredForHold)
        {
            _actionTriggeredForHold = true;
            var unit = _holdingUnit;
            var action = _activeHoldAction;
            CancelHold();
            TriggerHoldAction(vm, unit, action);
        }
    }

    private static void TriggerHoldAction(EquipmentViewModel vm, EquipmentUnitDetail unit, HoldAction action)
    {
        var dashboard = vm.Dashboard;

        if (dashboard.SelectEquipmentUnitCommand?.CanExecute(unit) == true)
            dashboard.SelectEquipmentUnitCommand.Execute(unit);

        if (action == HoldAction.WriteOff)
        {
            if (dashboard.StartWriteOffCommand?.CanExecute(unit) == true)
                dashboard.StartWriteOffCommand.Execute(unit);
        }
        else if (action == HoldAction.Replace)
        {
            if (dashboard.StartReplaceCommand?.CanExecute(unit) == true)
                dashboard.StartReplaceCommand.Execute(unit);
        }
    }

    private void ApplyHoldGradient(HoldAction action)
    {
        if (_activeHoldBorder is null)
            return;

        if (action == HoldAction.Replace)
        {
            _activeHoldBorder.Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
                GradientStops =
                [
                    new GradientStop(Color.Parse("#44D1FAE5"), 0.0),
                    new GradientStop(Color.Parse("#5534D399"), 0.55),
                    new GradientStop(Color.Parse("#66059669"), 1.0)
                ]
            };
        }
        else
        {
            _activeHoldBorder.Background = new LinearGradientBrush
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
        }
    }

    private void UpdateHoldFill(double progress)
    {
        _activeHoldBorder ??= _holdingUnit is null ? null : FindHoldBorderForUnit(_holdingUnit);
        if (_activeHoldBorder is null)
            return;

        _activeHoldBorder.Opacity = progress > 0 ? 1.0 : 0.0;
        if (_activeHoldBorder.RenderTransform is ScaleTransform scale)
        {
            scale.ScaleX = progress;
            scale.ScaleY = 1.0;
        }
        else
        {
            _activeHoldBorder.RenderTransformOrigin = new RelativePoint(0, 0.5, RelativeUnit.Relative);
            _activeHoldBorder.RenderTransform = new ScaleTransform(progress, 1.0);
        }
    }

    private void CancelHold()
    {
        _holdTimer.Stop();
        UpdateHoldFill(0);
        _activeHoldBorder = null;
        _holdingUnit = null;
        _activeHoldAction = HoldAction.None;
        _actionTriggeredForHold = false;
    }

    private Border? FindHoldBorderForUnit(EquipmentUnitDetail unit)
    {
        foreach (var visual in this.GetVisualDescendants())
        {
            if (visual is Border border &&
                border.Name == "HoldFillBorder" &&
                ReferenceEquals(border.DataContext, unit))
            {
                return border;
            }
        }

        return null;
    }
}