using CommunityToolkit.Mvvm.ComponentModel;
using Project2FA.Services;
using System;
using System.Collections;
using System.Windows.Input;
using System.Text.Json.Serialization;


#if WINDOWS_UWP
using Windows.UI.Xaml.Controls;
#else
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
#endif

namespace Project2FA.Repository.Models
{
#if !WINDOWS_UWP
    [Bindable]
#endif
    public partial class CategoryModel : ObservableObject, ICloneable
    {
        private string _unicodeString;
        [JsonConverter(typeof(EncryptedStringConverter))]
        public string UnicodeString
        { 
            get => _unicodeString; 
            set => SetProperty(ref _unicodeString, value);
        }

        private string _unicodeIndex;

        public string UnicodeIndex
        { 
            get => _unicodeIndex; 
            set => SetProperty(ref _unicodeIndex, value);
        }

        private FontIdentifikationModel _selectedIconItem;

        [JsonIgnore]
        public FontIdentifikationModel SelectedIconItem
        {
            get => _selectedIconItem;
            set => SetProperty(ref _selectedIconItem, value);
        }

        [JsonIgnore]
        public IEnumerable AvailableIcons { get; set; }

        [JsonIgnore]
        public ICommand DeleteCommand { get; set; }

        private string _name;
        [JsonConverter(typeof(EncryptedStringConverter))]
        public string Name 
        { 
            get => _name; 
            set => SetProperty(ref _name, value);
        }

        private bool _isSelected;
        public bool IsSelected
        { 
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        private Guid _guid;
        public Guid Guid
        { 
            get => _guid; 
            set => _guid = value; 
        }

        // Clone the object except IsSelected
        public object Clone()
        {
            return new CategoryModel { UnicodeString = UnicodeString, UnicodeIndex = UnicodeIndex, Guid = Guid, Name = Name };
        }
    }
}
