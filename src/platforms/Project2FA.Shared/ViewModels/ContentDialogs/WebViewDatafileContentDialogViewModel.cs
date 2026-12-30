using Project2FA.Services.WebDAV;
using System.Threading.Tasks;
using WebDAVClient.Types;
using Project2FA.Core;
using System.Windows.Input;
using Project2FA.Repository.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UNOversal.Services.Dialogs;
using UNOversal.Services.Secrets;
using UNOversal.Ioc;


#if WINDOWS_UWP
using Project2FA.UWP;
#else
using Project2FA.UnoApp;
using Microsoft.UI.Xaml.Data;
#endif

namespace Project2FA.ViewModels
{
#if !WINDOWS_UWP
    [Bindable]
#endif
    public partial class WebViewDatafileContentDialogViewModel : ObservableObject, IDialogInitialize
    {
        private string _webDAVServerBackgroundUrl;
        private bool _isLoading;
        private bool _chooseItemPossible;
        private bool _createDatafileCase;

        private bool _isNextcloudServer;

        private bool _isOwnCloudServer;
        private string _title;
        private string _webDAVProductName;
        private WebDAVFileOrFolderModel _selectedItem;
        private string _primaryButtonText;
        public ICommand WebDAVBackCommand { get; }
        public ICommand PrimaryButtonCommand { get; }

        public WebViewDatafileContentDialogViewModel()
        {
            WebDAVBackCommand = new RelayCommand(() =>
            {
                Directory.SelectedPathIndex = Directory.GetPathDepth - 1;
            });
            PrimaryButtonCommand = new RelayCommand(() =>
            {
                if (SelectedItem != null)
                {
                    ChoosenOneDatafile = SelectedItem;
                }
            });

        }

        public void Initialize(IDialogParameters parameters)
        {
            parameters.TryGetValue<bool>("CreateDatafileCase", out _createDatafileCase);
            parameters.TryGetValue<bool>("IsNextcloudServer", out _isNextcloudServer);
            parameters.TryGetValue<bool>("IsOwnCloudServer", out _isOwnCloudServer);

            if(_isNextcloudServer || _isOwnCloudServer)
            {
                string serviceName = _isNextcloudServer == true ? "Nextcloud" : "ownCloud";
                LoadProperties(serviceName);
            }

            //if (parameters.TryGetValue<Status>("Status", out Status result))
            //{
            //    LoadProperties(result);
            //}
            Title = _createDatafileCase ? 
                Strings.Resources.WebViewDatafileContentDialogChooseFolder : 
                Strings.Resources.WebViewDatafileContentDialogChooseFile;
            PrimaryButtonText = _createDatafileCase ? 
                Strings.Resources.WebViewDatafileContentDialogChooseFolder :
                Strings.Resources.WebViewDatafileContentDialogChooseFile;
            StartLoading(_createDatafileCase);
        }

        private void LoadProperties(string serviceName)
        {
            WebDAVProductName = serviceName;
            ISecretService secretService = App.Current.Container.Resolve<ISecretService>();
            WebDAVServerBackgroundUrl = secretService.Helper.ReadSecret(Constants.ContainerName, "WDServerAddress") + "/index.php/apps/theming/image/background";
        }

        private Task StartLoading(bool createDatafile)
        {
            return Directory.StartDirectoryListing(createDatafile);
        }

        public WebDAVDirectoryService Directory => WebDAVDirectoryService.Instance;

        public string WebDAVServerBackgroundUrl
        {
            get => _webDAVServerBackgroundUrl;
            set => SetProperty(ref _webDAVServerBackgroundUrl, value);
        }
        public string WebDAVProductName
        {
            get => _webDAVProductName;
            set => SetProperty(ref _webDAVProductName, value);
        }
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }
        public WebDAVFileOrFolderModel SelectedItem
        {
            get => _selectedItem;
            set
            {
                // If we are in create datafile case and the new value is null and we have a selected item, we don't want to set it to null.
                if (_createDatafileCase && value is null && _selectedItem != null)
                {
                    return;
                }

                if (SetProperty(ref _selectedItem, value))
                {
                    bool notvalid = false;
                    if (value != null)
                    {
                        if (value.ContentType != null)
                        {
                            if (value.Name.EndsWith("2fa"))
                            {
                                ChooseItemPossible = true;
                            }
                        }
                        else if(value.IsDirectory && _createDatafileCase)
                        {
                            ChooseItemPossible = true;
                        }
                        else
                        {
                            notvalid = true;
                        }
                    }
                    else
                    {
                        notvalid = true;
                    }
                    if (notvalid)
                    {
                        ChooseItemPossible = false;
                    }
                }
            }
        }

        public bool ChooseItemPossible 
        {
            get => _chooseItemPossible;
            set => SetProperty(ref _chooseItemPossible, value);
        }
        public WebDAVFileOrFolderModel ChoosenOneDatafile { get; private set; }
        public string Title 
        {
            get => _title;
            private set => SetProperty(ref _title, value);
        }
        public string PrimaryButtonText 
        { 
            get => _primaryButtonText;
            set => SetProperty(ref _primaryButtonText, value);
        }
    }
}
