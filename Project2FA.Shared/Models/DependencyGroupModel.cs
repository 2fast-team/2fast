using System.Collections.ObjectModel;
#if WINDOWS_UWP
using System.Collections;
using Project2FA.UWP.Controls;
#endif

namespace Project2FA.Repository.Models
{
#if WINDOWS_UWP && NET10_0_OR_GREATER
    /// <summary>
    /// Generic group data model.
    /// </summary>
    [WinRT.GeneratedBindableCustomPropertyAttribute]
#endif
#if WINDOWS_UWP
    public partial class DependencyGroupModel : ICollectionGroupSource
#else
    public partial class DependencyGroupModel
#endif
    {
        public string GroupName { get; set; } = string.Empty;
        public ObservableCollection<DependencyModel> Items { get; set; } = new ObservableCollection<DependencyModel>();

#if WINDOWS_UWP
        object ICollectionGroupSource.Group => this;

        IEnumerable ICollectionGroupSource.GroupItems => Items;
#endif

        public override string ToString()
        {
            return this.GroupName;
        }
    }

}
