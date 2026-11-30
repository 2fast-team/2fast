using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Project2FA.Core.Messenger;
using Project2FA.Core.Utils;
using Project2FA.Repository.Models;
using Project2FA.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using UNOversal.Services.Dialogs;
using Windows.Storage.Streams;
using Windows.Storage;
using CommunityToolkit.WinUI.Collections;
using UNOversal.Services.Serialization;

#if WINDOWS_UWP
using Windows.UI.Xaml.Controls;
#else
using Microsoft.UI.Xaml.Controls;
#endif

namespace Project2FA.ViewModels
{
    public partial class ManageCategoriesContentDialogViewModel : ObservableRecipient, IDialogInitializeAsync
    {
        public ICommand CreateCategoryCommand { get; }
        public ICommand PrimaryCommand { get; }
        public ICommand DeleteCategoryCommand { get; }
        private bool _dataChanged;
        private FontIdentifikationModel _selectedIconItem;
        private bool _canCreate;
        private ISerializationService SerializationService { get; }
        public AdvancedCollectionView ACVCollection { get; private set; }

        public ObservableCollection<FontIdentifikationModel> IconSourceCollection { get; private set; } = new ObservableCollection<FontIdentifikationModel>();
        public ObservableCollection<CategoryModel> TempGlobalCategories { get; private set; } = new ObservableCollection<CategoryModel>();
        private string _label;

        public ManageCategoriesContentDialogViewModel(ISerializationService serializationService)
        {
            SerializationService = serializationService;
            CreateCategoryCommand = new AsyncRelayCommand(CreateCategoryCommandTask);
            PrimaryCommand = new AsyncRelayCommand(PrimaryCommandTask);
            DeleteCategoryCommand = new AsyncRelayCommand<CategoryModel>(DeleteCategoryCommandTask);
        }



        public async Task InitializeAsync(IDialogParameters parameters)
        {
            
            //ObservableCollection<SymbolModel> tempCollection = new ObservableCollection<SymbolModel>();
            //foreach (Symbol symbol in (Symbol[])Enum.GetValues(typeof(Symbol)))
            //{
            //    tempCollection.Add(new SymbolModel { Symbol = symbol, Name = symbol.ToString() });
            //}
            StorageFile file = await StorageFile.GetFileFromApplicationUriAsync(new Uri($"ms-appx:///Assets/JSONs/CategoryIcons.json"));
            IRandomAccessStreamWithContentType randomStream = await file.OpenReadAsync();
            using StreamReader r = new StreamReader(randomStream.AsStreamForRead());
            IconSourceCollection.AddRange(SerializationService.Deserialize<ObservableCollection<FontIdentifikationModel>>(await r.ReadToEndAsync()));
            ACVCollection = new AdvancedCollectionView(IconSourceCollection, true);
            ACVCollection.SortDescriptions.Add(new SortDescription("Name", SortDirection.Ascending));
            TempGlobalCategories ??= new ObservableCollection<CategoryModel>();
            for (int i = 0; i < DataService.Instance.GlobalCategories.Count; i++)
            {
                // clone the item without a reference
                CategoryModel category = (CategoryModel)DataService.Instance.GlobalCategories[i].Clone();
                category.AvailableIcons = ACVCollection;
                category.DeleteCommand = DeleteCategoryCommand;
                if (uint.TryParse(category.UnicodeIndex, out uint unicodeIndex))
                {
                    category.SelectedIconItem = IconSourceCollection.FirstOrDefault(icon => icon.UnicodeIndex == unicodeIndex);
                }
                TempGlobalCategories.Add(category);
            }

        }


        private Task PrimaryCommandTask()
        {
            DataService.Instance.GlobalCategories.AddRange(TempGlobalCategories, true);
            DataService.Instance.WriteLocalDatafile();
            Messenger.Send(new CategoriesChangedMessage(true));
            return Task.CompletedTask;
            
        }

        private Task CreateCategoryCommandTask()
        {
            // no duplicate allowed
            if (TempGlobalCategories.Where(x => x.Name == Label).FirstOrDefault() == null)
            {
                DataChanged = true;
                TempGlobalCategories.Add(new CategoryModel 
                { 
                    Guid = Guid.NewGuid(),
                    IsSelected = false,
                    UnicodeString = SelectedIconItem.UnicodeString,
                    UnicodeIndex = SelectedIconItem.UnicodeIndex.ToString(),
                    SelectedIconItem = SelectedIconItem,
                    AvailableIcons = ACVCollection,
                    DeleteCommand = DeleteCategoryCommand,
                    Name = Label });
            }
            else
            {
                // show error
            }
            
            return Task.CompletedTask;
        }

        private Task DeleteCategoryCommandTask(CategoryModel model)
        {
            TempGlobalCategories.Remove(model);
            return Task.CompletedTask;
        }
        private void ValidateInput()
        {
            if (!string.IsNullOrWhiteSpace(Label) && SelectedIconItem != null)
            {
                CanCreate = true;
            }
            else
            {
                CanCreate = false;
            }
        }



        public string Label
        {
            get => _label;
            set 
            { 
                if(SetProperty(ref _label, value))
                {
                    ValidateInput();
                }
            }
        }

        public bool DataChanged
        {
            get => _dataChanged;
            set => SetProperty(ref _dataChanged, value);
        }

        public FontIdentifikationModel SelectedIconItem 
        {
            get => _selectedIconItem;
            set
            {
                if(SetProperty(ref _selectedIconItem, value))
                {
                    ValidateInput();
                }
            }
        }

        public bool CanCreate 
        { 
            get => _canCreate; 
            set => SetProperty(ref _canCreate, value);
        }
    }
}
