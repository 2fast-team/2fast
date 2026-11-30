#nullable enable
using System;
using System.Collections;
using System.Collections.Specialized;

namespace Project2FA.UWP.Controls;

public sealed partial class CollectionViewGroup : IDisposable
{
    private readonly INotifyCollectionChanged? _notifyingItems;

    public CollectionViewGroup(ICollectionGroupSource group)
    {
        Group = group.Group;
        GroupName = group.GroupName;
        GroupItems = group.GroupItems;

        _notifyingItems = GroupItems as INotifyCollectionChanged;
        if (_notifyingItems != null)
        {
            _notifyingItems.CollectionChanged += OnGroupItemsChanged;
        }
    }

    public object Group { get; }
    public string GroupName { get; }
    public IEnumerable GroupItems { get; }
    public event EventHandler? ItemsChanged;

    public void Dispose()
    {
        if (_notifyingItems != null)
        {
            _notifyingItems.CollectionChanged -= OnGroupItemsChanged;
        }
    }

    private void OnGroupItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ItemsChanged?.Invoke(this, EventArgs.Empty);
    }
}
