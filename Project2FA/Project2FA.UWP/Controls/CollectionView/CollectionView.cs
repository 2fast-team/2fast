#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Project2FA.UWP.Controls;

public sealed partial class CollectionView : ObservableCollection<object>, IDisposable
{
    private readonly IEnumerable _source;
    private readonly bool _isGrouped;
    private readonly List<CollectionViewGroup> _groups = new List<CollectionViewGroup>();
    private INotifyCollectionChanged? _notifyingSource;
    private int _currentPosition = -1;

    public CollectionView(IEnumerable source, bool isGrouped, string? itemsPath)
    {
        _source = source;
        _isGrouped = isGrouped;

        if (isGrouped && itemsPath != null && !string.Equals(itemsPath, "Items", StringComparison.Ordinal))
        {
            throw new NotSupportedException($"The reflection-free grouped view supports the 'Items' path only, not '{itemsPath}'.");
        }

        CollectionGroups = new ObservableCollection<object>();
        Refresh();

        if (_source is INotifyCollectionChanged notifyingSource)
        {
            _notifyingSource = notifyingSource;
            _notifyingSource.CollectionChanged += OnSourceChanged;
        }
    }

    public ObservableCollection<object> CollectionGroups { get; }
    public object? CurrentItem => _currentPosition >= 0 && _currentPosition < Count ? this[_currentPosition] : null;
    public int CurrentPosition => _currentPosition;
    public bool IsCurrentAfterLast => _currentPosition >= Count;
    public bool IsCurrentBeforeFirst => _currentPosition < 0;

    public event EventHandler? CurrentChanged;
    public event EventHandler<CollectionViewCurrentChangingEventArgs>? CurrentChanging;

    public bool MoveCurrentTo(object? item) => MoveCurrentToPosition(IndexOf(item!));
    public bool MoveCurrentToFirst() => MoveCurrentToPosition(Count > 0 ? 0 : -1);
    public bool MoveCurrentToLast() => MoveCurrentToPosition(Count - 1);
    public bool MoveCurrentToNext() => MoveCurrentToPosition(_currentPosition + 1);
    public bool MoveCurrentToPrevious() => MoveCurrentToPosition(_currentPosition - 1);

    public bool MoveCurrentToPosition(int index)
    {
        if (index == _currentPosition)
        {
            return true;
        }

        if (index < -1 || index >= Count)
        {
            return false;
        }

        var args = new CollectionViewCurrentChangingEventArgs();
        CurrentChanging?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        _currentPosition = index;
        CurrentChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Refresh();
    }

    private void OnGroupItemsChanged(object? sender, EventArgs e)
    {
        RefreshItems();
    }

    private void Refresh()
    {
        foreach (var group in _groups)
        {
            group.ItemsChanged -= OnGroupItemsChanged;
            group.Dispose();
        }

        _groups.Clear();
        CollectionGroups.Clear();

        if (_isGrouped)
        {
            foreach (var item in _source)
            {
                if (item is not ICollectionGroupSource groupSource)
                {
                    throw new InvalidOperationException("Every item in a grouped source must implement ICollectionGroupSource.");
                }

                var group = new CollectionViewGroup(groupSource);
                group.ItemsChanged += OnGroupItemsChanged;
                _groups.Add(group);
                CollectionGroups.Add(groupSource.Group);
            }
        }

        RefreshItems();
    }

    private void RefreshItems()
    {
        Items.Clear();

        if (_isGrouped)
        {
            foreach (var group in _groups)
            {
                foreach (var item in group.GroupItems)
                {
                    Items.Add(item!);
                }
            }
        }
        else
        {
            foreach (var item in _source)
            {
                Items.Add(item!);
            }
        }

        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));

        if (_currentPosition >= Count)
        {
            _currentPosition = Count - 1;
            CurrentChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose()
    {
        if (_notifyingSource != null)
        {
            _notifyingSource.CollectionChanged -= OnSourceChanged;
            _notifyingSource = null;
        }

        foreach (var group in _groups)
        {
            group.ItemsChanged -= OnGroupItemsChanged;
            group.Dispose();
        }

        _groups.Clear();
        CollectionGroups.Clear();
    }
}

public sealed class CollectionViewCurrentChangingEventArgs : EventArgs
{
    public bool Cancel { get; set; }
}
