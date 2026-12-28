
using Project2FA.Repository.Models;
using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Windows.Storage.AccessCache;
using Windows.Storage.Pickers;
using Project2FA.Strings;
using Windows.Storage;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using UNOversal.Services.File;
using UNOversal.Navigation;
using UNOversal.Services.Dialogs;
using Project2FA.Core;
using Project2FA.Core.Services.Crypto;
using UNOversal.Services.Logging;
using Project2FA.Services;
using UNOversal.Services.Serialization;
using UNOversal.Services.Secrets;

#if WINDOWS_UWP && NET9_0_OR_GREATER
using WinRT;
#endif


#if WINDOWS_UWP
using Project2FA.UWP;
using Project2FA.UWP.Views;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml;
#else
using Microsoft.UI.Xaml.Data;
using Project2FA.UnoApp;
using Project2FA.Uno.Views;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml;
#endif

namespace Project2FA.ViewModels
{
#if !WINDOWS_UWP
    [Bindable]
#endif
    public partial class NewDataFilePageViewModel : DatafileViewModelBase
    {
        private IFileService FileService { get; set; }

        private IDialogService DialogService { get; set; }
        private ISerializationService SerializationService { get; set; }
        private ISecretService SecretService { get; set; }
        private INavigationService NaviationService { get; set; }
        public ICommand SetAndCreateLocalDatafileCommand { get; private set; }
        public ICommand SetAndCreateWebDAVDatafileCommand { get; private set; }
        public ICommand WebDAVFlowLoginCommand { get; private set; }
        private ILoggingService LoggingService { get; set; }
        private bool _selectWebDAV;
        private bool _webDAVIsSuccessLogin;

        private string _errorText, _folderPath;

        /// <summary>
        /// Constructor
        /// </summary>
        public NewDataFilePageViewModel()
        {
            
        }

        /// <summary>
        /// Constructor
        /// </summary>
        public NewDataFilePageViewModel(
            IFileService fileService, 
            IDialogService dialogService,
            INavigationService navigationService,
            ISerializationService serializationService,
            ISecretService secretService,
            ILoggingService loggingService) : 
            base()
        {
            NaviationService = navigationService;
            SerializationService = serializationService;
            SecretService = secretService;
            DialogService = dialogService;
            FileService = fileService;
            LoggingService = loggingService;
            WebDAVLoginRequiered = true;
            WebDAVDatafilePropertiesEnabled = false;

            SetAndCreateLocalDatafileCommand = new AsyncRelayCommand(async () =>
            {
                await SetAndCreateLocalDatafile(false);
            });

            SetAndCreateWebDAVDatafileCommand = new AsyncRelayCommand(async () =>
            {
                await SetAndCreateLocalDatafile(true);
            });


            CheckServerAddressCommand = new AsyncRelayCommand(CheckServerStatus);

            ConfirmErrorCommand = new RelayCommand(() =>
            {
                ShowError = false;
            });

            LoginCommand = new AsyncRelayCommand(CheckLoginAsync);

            ChangePathCommand = new AsyncRelayCommand(async () =>
            {
#if !WINDOWS_UWP
                await SaveFileAsync();
#else
                await SetLocalPath(true); //change path is true
#endif
            });

            WebDAVLoginCommand = new AsyncRelayCommand(WebDAVLoginCommandTask);

            WebDAVFlowLoginCommand = new AsyncRelayCommand(WebDAVFlowLoginCommandTask);
        }

        private async Task WebDAVFlowLoginCommandTask()
        {
            //SecretService.Helper.ReadSecret(Constants.ContainerName, "WDPassword");
            //SecretService.Helper.ReadSecret(Constants.ContainerName, "WDUsername");
            var serverAddress = SecretService.Helper.ReadSecret(Constants.ContainerName, "WDServerAddress");
            if (ServerAddress != serverAddress)
            {
                var dialog = new WebDAVAuthContentDialog();
                var param = new DialogParameters();
                param.Add("serverAddress", ServerAddress);
                // Login Flow v2 is a Nextcloud-only feature. On Nextcloud the external
                // flow starts automatically; ownCloud falls back to the embedded WebView (v1).
                param.Add("autoStartFlowV2", IsNextcloudServer);
                param.Add("IsOwnCloudServer", IsOwnCloudServer);
                await DialogService.ShowDialogAsync(dialog, param);

                WebDAVIsSuccessLogin = dialog.ViewModel.IsSuccessFlag;

            }

            if (WebDAVIsSuccessLogin)
            {
                var webdavDialog = new WebViewDatafileContentDialog();
                var dataFileParams = new DialogParameters();
                dataFileParams.Add("CreateDatafileCase", true);
                var result = await DialogService.ShowDialogAsync(webdavDialog, dataFileParams);
                switch (result)
                {
                    case ContentDialogResult.None:
                        break;
                    case ContentDialogResult.Primary:
                        ChoosenOneWebDAVFile = webdavDialog.ViewModel.SelectedItem;
                        break;
                    case ContentDialogResult.Secondary:
                        break;
                    default:
                        break;
                }
            }
        }

        /// <summary>
        /// Checks the inputs and enables / disables the submit button
        /// </summary>
        public override async Task CheckInputs()
        {
            if (!string.IsNullOrEmpty(DateFileName))
            {
                if (!string.IsNullOrEmpty(Password) && !string.IsNullOrEmpty(PasswordRepeat))
                {
                    if (SelectWebDAV)
                    {
                        if (Password == PasswordRepeat)
                        {
                            DatafileBTNActive = true;
                        }
                        else
                        {
                            DatafileBTNActive = false;
                        }
                    }
                    else
                    {
                        if (!await CheckIfNameExists(DateFileName + ".2fa"))
                        {
                            if (Password == PasswordRepeat && (LocalStorageFolder != null || LocalStorageFile != null))
                            {
                                DatafileBTNActive = true;
                            }
                            else
                            {
                                DatafileBTNActive = false;
                            }
                        }
                        else
                        {
                            ShowError = true;
                            ErrorText = Resources.NewDatafileContentDialogDatafileExistsError;
                        }
                    }
                }
                else
                {
                    DatafileBTNActive = false;
                }
            }
            else
            {
                DatafileBTNActive = false;
            }
        }

        private async Task WebDAVLoginCommandTask()
        {
            await WebDAVLogin(true);
        }
#if WINDOWS_UWP && NET9_0_OR_GREATER
        [DynamicWindowsRuntimeCast(typeof(Style))]
#endif
        private async Task SetAndCreateLocalDatafile(bool isWebDAV)
        {
            if (!DateFileName.Contains(".2fa"))
            {
                DateFileName += ".2fa";
            }

            DatafileModel model = new DatafileModel() { 
                IV = Aes.Create().IV, 
                Salt = CryptoService.GenerateRandomSalt(),
                Collection = new System.Collections.ObjectModel.ObservableCollection<TwoFACodeModel>(), 
                Version = 2 };
            if (isWebDAV)
            {
                LocalStorageFolder = ApplicationData.Current.LocalFolder;
            }
            try
            {
                bool created;
                if (LocalStorageFolder != null)
                {
                    created = await FileService.WriteStringAsync(
                        DateFileName,
                        SerializationService.Serialize(model),
                        LocalStorageFolder);
                }
                else
                {
#if __ANDROID__
                    // create new thread for buggy Android, else NetworkOnMainThreadException 
                    await Task.Run(async () => {
                        await FileIO.WriteTextAsync(LocalStorageFile, SerializationService.Serialize(model));
                    });
#else
                    await FileIO.WriteTextAsync(LocalStorageFile, SerializationService.Serialize(model));
#endif
                }

#if !WINDOWS_UWP
                // load file from local folder
                //LocalStorageFile = await LocalStorageFolder.GetFileAsync(DateFileName);
#endif

                var result = await CreateDataFileSettings(isWebDAV);
                if (result)
                {
                    App.ShellPageInstance.ViewModel.NavigationIsAllowed = true;
                    await NaviationService.NavigateAsync("/" + nameof(AccountCodePage));
                }
                else
                {
                    // TODO error Dialog
                }

            }
            catch (Exception exc)
            {
                await LoggingService.LogException(exc, SettingsService.Instance.LoggingSetting);
#if WINDOWS_UWP
                TrackingManager.TrackExceptionCatched(nameof(SetAndCreateLocalDatafile),exc);
#endif
                if (exc.Message.Contains("E_ACCESSDENIED"))
                {
                    var dialog = new ContentDialog();
                    dialog.Title = Resources.NewDatafileAccessErrorTitle;
                    dialog.Content = Resources.NewDatafileAccessErrorDesc;
                    dialog.PrimaryButtonStyle = App.Current.Resources[Constants.AccentButtonStyleName] as Style;
                    dialog.PrimaryButtonText = Resources.Confirm;
                    await DialogService.ShowDialogAsync(dialog, new DialogParameters());
                }
                else
                {
                    var result = await Utils.ErrorDialogs.WritingDatafileError(true);
                    if (result == ContentDialogResult.Primary)
                    {
                        await SetAndCreateLocalDatafile(isWebDAV);
                    }
                }
            }
        }

        private async Task<bool> SaveFileAsync()
        {
            if (!DateFileName.Contains(".2fa"))
            {
                DateFileName += ".2fa";
            }

            var saveFilePicker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                SuggestedFileName = DateFileName
            };
#if ANDROID
            var androidFlags = Android.Content.ActivityFlags.GrantReadUriPermission |
                Android.Content.ActivityFlags.GrantWriteUriPermission |
                Android.Content.ActivityFlags.GrantPersistableUriPermission |
                Android.Content.ActivityFlags.GrantPrefixUriPermission;
            // set the persistent access to the file
            FilePickerHelper.RegisterOnBeforeStartActivity(saveFilePicker, (intent) =>
            {
                intent.AddFlags(androidFlags);
            });
#endif
            IsLoading = true;
            var file = await saveFilePicker.PickSaveFileAsync();
            IsLoading = false;
            if (file != null)
            {
                FolderPath = file.Path.Replace(file.Name, string.Empty);
                LocalStorageFile = file;

                CheckInputs();
                return true;
            }
            else
            {
                //the path, but cancel the dialog 
                return false;
            }
            //saveFilePicker.FileTypeChoices.Add("2FA files", new System.Collections.Generic.List<string>() { ".2fa" });
        }


        /// <summary>
        /// Starts a folder picker to pick a datafile from a local path
        /// </summary>
        /// <returns>boolean</returns>
        public async Task<bool> SetLocalPath(bool changePath = false)
        {
            SelectedIndex = 1;
            var folderPicker = new FolderPicker
            {
                SuggestedStartLocation = PickerLocationId.ComputerFolder
            };
            folderPicker.FileTypeFilter.Add("*");

            IsLoading = true;
            var folder = await folderPicker.PickSingleFolderAsync();
            if (folder != null)
            {
                IsLoading = false;
#if WINDOWS_UWP
                //set folder to the access list
                StorageApplicationPermissions.FutureAccessList.Add(folder, "metadata");
#endif
                LocalStorageFolder = folder;

                CheckInputs();
                return true;
            }
            else
            {
                //prevents the change of the index, if the user want to change
                //the path, but cancel the dialog 
                IsLoading = false;
                if (!changePath)
                {
                    SelectedIndex = 0;
                }
                return false;
            }
        }
#region GetSet

        public string ErrorText
        {
            get => _errorText;
            set
            {
                SetProperty(ref _errorText, value);
            }
        }

        public bool SelectWebDAV 
        { 
            get => _selectWebDAV;
            set => SetProperty(ref _selectWebDAV, value);
        }
        public string FolderPath 
        { 
            get => _folderPath;
            set => SetProperty(ref _folderPath, value);
        }

        public bool WebDAVIsSuccessLogin
        {
            get => _webDAVIsSuccessLogin;
            set => SetProperty(ref _webDAVIsSuccessLogin, value);
        }
        #endregion
    }
}
