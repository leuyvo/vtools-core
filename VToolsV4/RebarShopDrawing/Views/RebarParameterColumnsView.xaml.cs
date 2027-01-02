using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using VToolsV4.Core.ViewModels;

namespace VToolsV4.RebarShopDrawing.Views;

public partial class RebarParameterColumnsView : Window
{
    private readonly List<string> _draft;
    private string _query = "";

    public ICollectionView Options { get; }
    public bool HasOptions { get; }
    public ObservableCollection<string> OrderPreview { get; } = [];
    public IReadOnlyList<string> SelectedColumns => _draft.ToArray();

    public RebarParameterColumnsView(IReadOnlyList<string> available, IReadOnlyList<string> selected)
    {
        _draft = selected.ToList();
        var selectedNames = new HashSet<string>(selected, StringComparer.Ordinal);
        var options = available.Union(selected, StringComparer.Ordinal)
            .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
            .Select(name => new ParameterChoice(name, selectedNames.Contains(name))).ToList();
        foreach (var option in options)
            option.PropertyChanged += OptionChanged;

        HasOptions = options.Count > 0;
        Options = CollectionViewSource.GetDefaultView(options);
        Options.Filter = option => option is ParameterChoice choice &&
            CultureInfo.CurrentCulture.CompareInfo.IndexOf(choice.Name, _query,
                CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

        UpdateOrderPreview();
        InitializeComponent();
        DataContext = this;
        Loaded += (_, _) => ParameterSearch.Focus();
    }

    private void FilterOptions(object sender, TextChangedEventArgs e)
    {
        _query = ((TextBox)sender).Text.Trim();
        Options.Refresh();
    }

    private void OptionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not ParameterChoice option || e.PropertyName != nameof(ParameterChoice.IsChecked)) return;
        if (option.IsChecked) _draft.Add(option.Name);
        else _draft.Remove(option.Name);
        UpdateOrderPreview();
    }

    private void UpdateOrderPreview()
    {
        OrderPreview.Clear();
        for (int i = 0; i < _draft.Count; i++)
            OrderPreview.Add($"{i + 1}. {_draft[i]}");
    }

    private void ToggleOptionWithSpace(object sender, KeyEventArgs e)
    {
        // A focused checkbox handles Space itself. This covers keyboard focus on the list item.
        if (e.Key != Key.Space || e.OriginalSource is not ListBoxItem || ParameterOptions.SelectedItem is not ParameterChoice option)
            return;
        option.IsChecked = !option.IsChecked;
        e.Handled = true;
    }

    private void Confirm(object sender, RoutedEventArgs e) => DialogResult = true;

    private sealed class ParameterChoice(string name, bool isChecked) : ViewModelBase
    {
        private bool _isChecked = isChecked;
        public string Name { get; } = name;
        public bool IsChecked { get => _isChecked; set => SetProperty(ref _isChecked, value); }
    }
}
