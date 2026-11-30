#nullable enable
using System.Collections;

namespace Project2FA.UWP.Controls;

public interface ICollectionGroupSource
{
    object Group { get; }

    string GroupName { get; }

    IEnumerable GroupItems { get; }
}
