#nullable enable
using System;
using System.Collections;
using System.ComponentModel;

namespace Project2FA.UWP.Controls;

public sealed partial class CollectionViewSource : INotifyPropertyChanged
{
    private object? _source;
    private bool _isSourceGrouped;
    private string? _itemsPath;

    public event PropertyChangedEventHandler? PropertyChanged;

    public object? Source
    {
        get => _source;
        set
        {
            _source = value;
            OnPropertyChanged(nameof(Source));
            UpdateView();
        }
    }

    public bool IsSourceGrouped
    {
        get => _isSourceGrouped;
        set
        {
            if (_isSourceGrouped == value)
            {
                return;
            }

            _isSourceGrouped = value;
            OnPropertyChanged(nameof(IsSourceGrouped));
            UpdateView();
        }
    }

    public string? ItemsPath
    {
        get => _itemsPath;
        set
        {
            if (_itemsPath == value)
            {
                return;
            }

            _itemsPath = value;
            OnPropertyChanged(nameof(ItemsPath));
            UpdateView();
        }
    }

    public CollectionView? View { get; private set; }

    private void UpdateView()
    {
        var nextView = Source is IEnumerable source
            ? new CollectionView(source, IsSourceGrouped, ItemsPath)
            : null;
        var previousView = View;
        View = nextView;
        previousView?.Dispose();
        OnPropertyChanged(nameof(View));
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
