using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using AssetInventory.Desktop.Models;
using AssetInventory.Desktop.ViewModels;

namespace AssetInventory.Desktop.Views;

public partial class InventoryDashboardView : UserControl
{
    private bool _suppressSelectionSync;

    public InventoryDashboardView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
    }

    private InventoryDashboardViewModel? ViewModel => DataContext as InventoryDashboardViewModel;

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        SyncUiFromViewModel();
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        SyncUiFromViewModel();
    }

    private void SyncUiFromViewModel()
    {
        var vm = ViewModel;
        if (vm is null) return;

        _suppressSelectionSync = true;
        try
        {
            var categoryCombo = this.FindControl<ComboBox>("CategoryCombo");
            if (categoryCombo is not null && categoryCombo.ItemsSource is null)
                categoryCombo.ItemsSource = vm.CategoryOptions;

            var platformCombo = this.FindControl<ComboBox>("PlatformCombo");
            if (platformCombo is not null && platformCombo.ItemsSource is null)
                platformCombo.ItemsSource = vm.PlatformOptions;
        }
        finally
        {
            _suppressSelectionSync = false;
        }
    }

    private void OnAddTypeClick(object? sender, RoutedEventArgs e)
    {
        var vm = ViewModel;
        if (vm is null) return;

        if (vm.AddTypeCommand.CanExecute(null))
        {
            vm.AddTypeCommand.Execute(null);
            return;
        }

        vm.AddTypeTemplate();
    }

    private void OnAddModelClick(object? sender, RoutedEventArgs e)
    {
        var vm = ViewModel;
        if (vm is null) return;

        if (vm.AddModelToSubcategoryCommand.CanExecute(null))
            vm.AddModelToSubcategoryCommand.Execute(null);
    }

    private void OnAddEquipmentUnitClick(object? sender, RoutedEventArgs e)
    {
        var vm = ViewModel;
        if (vm is null) return;

        if (vm.AddEquipmentUnitCommand.CanExecute(null))
            vm.AddEquipmentUnitCommand.Execute(null);
    }

    private void OnAddPaperTypeClick(object? sender, RoutedEventArgs e)
    {
        var vm = ViewModel;
        if (vm is null) return;

        if (vm.AddPaperTypeCommand.CanExecute(null))
            vm.AddPaperTypeCommand.Execute(null);
    }

    private void OnSubmitTicketClick(object? sender, RoutedEventArgs e)
    {
        var vm = ViewModel;
        if (vm is null) return;

        if (vm.SubmitSupportTicketCommand.CanExecute(null))
            vm.SubmitSupportTicketCommand.Execute(null);
    }

    private void OnMultiCriterionSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelectionSync) return;
        if (sender is not ListBox listBox) return;
        if (listBox.DataContext is not CriterionFieldItem field || !field.AllowMultipleSelection) return;

        var selected = listBox.SelectedItems?
            .OfType<string>()
            .Where(s => !string.IsNullOrWhiteSpace(s) && s is not "—" and not "-" && !CriterionFieldItem.IsHeaderOption(s))
            .Distinct(StringComparer.Ordinal)
            .ToList() ?? new List<string>();

        field.SelectedValues.Clear();
        foreach (var item in selected)
            field.SelectedValues.Add(item);

        field.SetValueDirect(selected.Count > 0 ? string.Join(", ", selected) : "—");
    }

    private void OnExpandAllEquipmentClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.ExpandAllEquipmentCommand.CanExecute(null) == true)
            ViewModel.ExpandAllEquipmentCommand.Execute(null);
    }

    private void OnCollapseAllEquipmentClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.CollapseAllEquipmentCommand.CanExecute(null) == true)
            ViewModel.CollapseAllEquipmentCommand.Execute(null);
    }

    private void OnExpandAllTemplatesClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.ExpandAllTemplatesCommand.CanExecute(null) == true)
            ViewModel.ExpandAllTemplatesCommand.Execute(null);
    }

    private void OnCollapseAllTemplatesClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.CollapseAllTemplatesCommand.CanExecute(null) == true)
            ViewModel.CollapseAllTemplatesCommand.Execute(null);
    }
}