using CommunityToolkit.Mvvm.ComponentModel;
using Project2FA.Repository.Models;
using UNOversal.Services.Dialogs;
using UNOversal.Services.File;
using UNOversal.Services.Secrets;
using Project2FA.Core;
using System;
using System.Threading.Tasks;
using System.Windows.Input;
using Windows.Storage;
using UNOversal.Ioc;
using WebDAVClient.Types;
using WebDAVClient.Exceptions;
using UNOversal.Services.Network;
using Project2FA.Strings;
using Project2FA.Core.Services.Crypto;
using UNOversal.Services.Logging;
using Project2FA.Services;
using System.Net;

#if WINDOWS_UWP
using Project2FA.UWP;
using Project2FA.UWP.Views;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
#else
using Project2FA.UnoApp;
using Project2FA.Uno.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
#endif

namespace Project2FA.ViewModels
{
    public partial class DatafileViewModelBase : ObservableObject
    {
        private string _serverAddress;
        private string _username;
        private int _selectedIndex = 0;
        private string _dateFileName;
        private bool _datafileBTNActive;
        private bool _isLoading;
        private bool _showError;

        private StorageFolder _localStorageFolder;

        private StorageFile _localStorageFile;
        private string _password, _passwordRepeat;
        private WebDAVFileOrFolderModel _choosenOneWebDAVFile;

        private string _webDAVPassword;
        private bool _webDAVDatafilePropertiesEnabled;
        private bool _webDAVLoginRequiered;
        private bool _webDAVDatafilePropertiesExpanded;
        private bool _isWebDAVCreationButtonEnable;
        private bool _webDAVLoginError;
        private bool _webDAVCredentialsEntered;

        private bool _isWebDAVServerAddressValid;
        private bool _isNextcloudServer;

        private bool _isOwnCloudServer;

        private bool _selectWebDAV;
        private bool _webDAVIsSuccessLogin;

        public ICommand PrimaryButtonCommand { get; internal set; }
        public ICommand ChangePathCommand { get; internal set; }
        public ICommand ConfirmErrorCommand { get; internal set; }
        public ICommand CheckServerAddressCommand { get; internal set; }

        //public ICommand ChooseWebDAVCommand { get; set; }

        public ICommand LoginCommand { get; set; }

        public ICommand WebDAVLoginCommand { get; internal set; }

        private ISecretService SecretService { get; }

        private IFileService FileService { get; }

        private IDialogService DialogService { get; }

        private ILoggingService LoggingService { get; }

        //public DatafileViewModelBase(ISecretService secretService, IFileService fileService, IDialogService dialogService)
        //{
        //    SecretService = secretService;
        //    FileService = fileService;
        //    DialogService = dialogService;
        //    ErrorsChanged += Model_ErrorsChanged;
        //}

        public DatafileViewModelBase()
        {
            SecretService = App.Current.Container.Resolve<ISecretService>();
            FileService = App.Current.Container.Resolve<IFileService>();
            DialogService = App.Current.Container.Resolve<IDialogService>();
            LoggingService = App.Current.Container.Resolve<ILoggingService>();
            //ErrorsChanged += Model_ErrorsChanged;
        }

        /// <summary>
        /// Checks the inputs and enables / disables the submit button
        /// </summary>
        public virtual Task CheckInputs()
        {
            return Task.CompletedTask;
        }

        /// <summary>
        /// Creates a local DB with the data from the datafile
        /// </summary>
        /// <param name="isWebDAV"></param>
        public async Task<bool> CreateDataFileSettings(bool isWebDAV)
        {
            try
            {
                string hash = CryptoService.CreateStringHash(Password);
                
                SettingsService.Instance.DataFilePasswordHash = hash;
                if (!DateFileName.Contains(".2fa"))
                {
                    DateFileName += ".2fa";
                }

#if __IOS__
                //save the file path for persistent access on iOS 
                Foundation.NSError error;
                Foundation.NSUrl url = Foundation.NSUrl.FromFilename(LocalStorageFile.Path);
                Foundation.NSData bookmark = url.CreateBookmarkData(Foundation.NSUrlBookmarkCreationOptions.WithSecurityScope, null, null, out error);
                Foundation.NSUserDefaults.StandardUserDefaults[Constants.ContainerName] = bookmark;
                Foundation.NSUserDefaults.StandardUserDefaults.Synchronize();
#endif

#if __ANDROID__
                // save the file path for persistable URI permission
                ContextHelper.Current.ContentResolver.TakePersistableUriPermission(
                    Android.Net.Uri.Parse(LocalStorageFile.Path),
                    Android.Content.ActivityFlags.GrantReadUriPermission | Android.Content.ActivityFlags.GrantWriteUriPermission);
#endif

#if WINDOWS_UWP
                SettingsService.Instance.DataFilePath = ChoosenOneWebDAVFile == null ? LocalStorageFolder.Path : ChoosenOneWebDAVFile.Path;
#else
                SettingsService.Instance.DataFilePath = ChoosenOneWebDAVFile == null ? LocalStorageFile.Path : ChoosenOneWebDAVFile.Path;
#endif
                SettingsService.Instance.DataFileName = DateFileName;
                SettingsService.Instance.DataFileWebDAVEnabled = isWebDAV;

                // write the password with the hash(key) in the secret vault
                SecretService.Helper.WriteSecret(Constants.ContainerName, hash, Password);
                return true;
            }
            catch (Exception exc)
            {
                await LoggingService.LogException(exc, SettingsService.Instance.LoggingSetting);
#if WINDOWS_UWP
                TrackingManager.TrackExceptionCatched(nameof(CreateDataFileSettings), exc);
#endif
                return false;
            }


        }

        /// <summary>
        /// Check if a .2fa datafile exists.
        /// </summary>
        /// <returns>true if the datafile exists with the name, else false</returns>
        public Task<bool> CheckIfNameExists(string name)
        {
            return FileService.FileExistsAsync(name, LocalStorageFolder);
        }

#region WebDAV
        /// <summary>
        /// Checkes the web dav login credentials
        /// </summary>
        public async Task<bool> CheckLoginAsync()
        {
            IsLoading = true;
            bool result = await WebDAVClient.Client.CheckUserLogin(ServerAddress, Username, WebDAVPassword);

            if (result)
            {
                SecretService.Helper.WriteSecret(Constants.ContainerName, "WDPassword", WebDAVPassword);
                SecretService.Helper.WriteSecret(Constants.ContainerName, "WDServerAddress", ServerAddress);
                SecretService.Helper.WriteSecret(Constants.ContainerName, "WDUsername", Username);
                IsLoading = false;
                return true;
            }
            else
            {
                IsLoading = false;
                return false;
            }
        }

        /// <summary>
        /// Checks the status of the web dav server
        /// </summary>
        public async Task<(bool success, Status? result)> CheckServerStatus()
        {
            IsWebDAVServerAddressValid = false;
            IsNextcloudServer = false;
            IsOwnCloudServer = false;
            INetworkService networkService = App.Current.Container.Resolve<INetworkService>();

            if (await networkService.GetIsInternetAvailableAsync())
            {
                try
                {
                    Status result = await CheckAndFixServerAddress();
                    if (result != null)
                    {
                        if (result.Installed && result.Maintenance == false)
                        {
                            IsWebDAVServerAddressValid = true;
                            // Login Flow v2 is a Nextcloud-only feature; ownCloud instances
                            // must fall back to the embedded WebView (Login Flow v1).
                            IsNextcloudServer = result.Productname != null &&
                                result.Productname.Contains("Nextcloud", StringComparison.OrdinalIgnoreCase);
                            IsOwnCloudServer = result.Productname != null &&
                                result.Productname.Contains("ownCloud", StringComparison.OrdinalIgnoreCase);
                            return (true, result);
                        }
                    }
                }
                catch (Exception exc)
                {
                    await LoggingService.LogException(exc, SettingsService.Instance.LoggingSetting);
#if WINDOWS_UWP
                    TrackingManager.TrackException(nameof(CheckServerStatus), exc);
#endif
                    return (false, null);
                }
            }
            else
            {
                //TODO Error Message: No internet is available
            }
            return (false, null);
        }

        /// <summary>
        /// Checks the web dav server address and improves it if necessary
        /// </summary>
        /// <returns></returns>
        public async Task<Status> CheckAndFixServerAddress()
        {
            if (!string.IsNullOrWhiteSpace(ServerAddress))
            {
                bool ignoreServerCertificateErrors = false;
                if (!ServerAddress.StartsWith("http"))
                {
                    ServerAddress = string.Format("https://{0}", ServerAddress);
                }

                try
                {
                    (Status response, System.Net.HttpStatusCode statusCode) = await WebDAVClient.Client.GetServerStatus(ServerAddress);
                    if (response == null)
                    {
                        ServerAddress = ServerAddress.Replace("https:", "http:");
                    }
                    else if(statusCode == System.Net.HttpStatusCode.Unauthorized)
                    {
                        (Status newResponse, System.Net.HttpStatusCode newStatusCode) = await WebDAVClient.Client.GetServerStatus(ServerAddress, 
                            networkCredential:new NetworkCredential(Username,Password));
                        if (newResponse != null)
                        {
                            return newResponse;
                        }
                    }
                    else
                    {
                        return response;
                    }
                }
                catch (ResponseError exc)
                {
                    await LoggingService.LogException(exc, SettingsService.Instance.LoggingSetting);
                    if (exc.Message.Equals("The certificate authority is invalid or incorrect"))
                    {
                        //TODO Error Message: The certificate authority is invalid or incorrect
                    }
                    return null;
                }

                if (ignoreServerCertificateErrors)
                {
                    (Status response, System.Net.HttpStatusCode statusCode) = await WebDAVClient.Client.GetServerStatus(ServerAddress, 
                        ignoreServerCertificateErrors:ignoreServerCertificateErrors);
                    if (response == null)
                    {
                        ServerAddress = ServerAddress.Replace("https:", "http:");
                    }
                    else
                    {
                        return response;
                    }
                }

                try
                {
                    (Status response, System.Net.HttpStatusCode statusCode) = await WebDAVClient.Client.GetServerStatus(ServerAddress);
                    if (response == null)
                    {
                        await ShowServerAddressNotFoundError();
                        return null;
                    }
                    else
                    {
                        return response;
                    }
                }
                catch (Exception e)
                {
                    await LoggingService.LogException(e, SettingsService.Instance.LoggingSetting);
                    await ShowServerAddressNotFoundError();
                    return null;
                }
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Checks the web dav login credentials and opens the folder/file selection dialog
        /// </summary>
        /// <param name="createDatafileCase"></param>
        /// <returns></returns>
        public async Task WebDAVFlowLoginCommandTask(bool createDatafileCase)
        {
            WebDAVIsSuccessLogin = false;

            var savedServerAddress = SecretService.Helper.ReadSecret(Constants.ContainerName, "WDServerAddress");
            var savedUsername = SecretService.Helper.ReadSecret(Constants.ContainerName, "WDUsername");
            var savedPassword = SecretService.Helper.ReadSecret(Constants.ContainerName, "WDPassword");
            bool hasSavedCredentials =
                !string.IsNullOrWhiteSpace(savedServerAddress) &&
                !string.IsNullOrWhiteSpace(savedUsername) &&
                !string.IsNullOrWhiteSpace(savedPassword);

            if (hasSavedCredentials)
            {
                ServerAddress = savedServerAddress;
                Username = savedUsername;
                WebDAVPassword = savedPassword;
                WebDAVIsSuccessLogin = await CheckLoginAsync();
            }

            if (!WebDAVIsSuccessLogin)
            {
                var dialog = new WebDAVAuthContentDialog();
#if !WINDOWS_UWP
                dialog.XamlRoot = Window.Current.Content.XamlRoot;
#endif
                var param = new DialogParameters();
                param.Add("serverAddress", string.IsNullOrWhiteSpace(ServerAddress) ? savedServerAddress : ServerAddress);
                // Login Flow v2 is a Nextcloud-only feature. On Nextcloud the external
                // flow starts automatically; ownCloud falls back to the embedded WebView (v1).
                param.Add("autoStartFlowV2", IsNextcloudServer);
                param.Add("IsOwnCloudServer", IsOwnCloudServer);
                await DialogService.ShowDialogAsync(dialog, param);

                if (dialog.ViewModel?.IsSuccessFlag == true)
                {
                    WebDAVIsSuccessLogin = true;
                }
            }

            if (!WebDAVIsSuccessLogin)
            {
                return;
            }

            if (WebDAVIsSuccessLogin)
            {
                var webdavDialog = new WebViewDatafileContentDialog();
                var dataFileParams = new DialogParameters();
#if !WINDOWS_UWP
                webdavDialog.XamlRoot = Window.Current.Content.XamlRoot;
#endif
                if(createDatafileCase)
                {
                    dataFileParams.Add("CreateDatafileCase", true);
                }
                dataFileParams.Add("IsNextcloudServer", IsNextcloudServer);
                dataFileParams.Add("IsOwnCloudServer", IsOwnCloudServer);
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

        public async Task WebDAVLogin(bool createDatafileCase)
        {
            IsLoading = true;

            // If credentials are not yet set, show the Login Flow v2 dialog first
            bool hasCredentials =
                !string.IsNullOrEmpty(SecretService.Helper.ReadSecret(Constants.ContainerName, "WDServerAddress")) &&
                !string.IsNullOrEmpty(SecretService.Helper.ReadSecret(Constants.ContainerName, "WDUsername"));

            if (!hasCredentials)
            {
                var authDialog = new WebDAVAuthContentDialog();
                var authParams = new DialogParameters();
                if (!string.IsNullOrWhiteSpace(ServerAddress))
                    authParams.Add("serverAddress", ServerAddress);

                var authResult = await App.Current.Container.Resolve<IDialogService>()
                    .ShowDialogAsync(authDialog, authParams);

                if (authResult != ContentDialogResult.Primary || authDialog.ViewModel?.IsSuccessFlag != true)
                {
                    IsLoading = false;
                    return;
                }

                // Sync the server address that the dialog resolved (may differ from what was typed)
                if (!string.IsNullOrEmpty(authDialog.ViewModel.ServerAddress))
                    ServerAddress = authDialog.ViewModel.ServerAddress;
            }

            (bool success, Status result) = await CheckServerStatus();
            if (success)
            {
                if (await CheckLoginAsync())
                {
                    WebDAVLoginRequiered = false;
                    WebDAVDatafilePropertiesEnabled = true;
                    WebDAVDatafilePropertiesExpanded = true;

                    var dialog = new WebViewDatafileContentDialog();
                    var param = new DialogParameters();
                    param.Add("CreateDatafileCase", createDatafileCase);
                    param.Add("Status", result);
                    ContentDialogResult dialogresult = await App.Current.Container.Resolve<IDialogService>().ShowDialogAsync(dialog, param);
                    if (dialogresult == ContentDialogResult.Primary)
                    {
                        ChoosenOneWebDAVFile = dialog.ViewModel.ChoosenOneDatafile;
                    }
                }
                else
                {
                    await ShowServerCredentialsError();
                }
            }
            else
            {
                if (result != null)
                {
                    if (result.Maintenance)
                    {
                        await ShowServerMaintenanceError();
                    }
                    if (!result.Installed)
                    {
                        await ShowServerNotInstalledError();
                    }
                }
                else
                {
                    await ShowServerAddressNotFoundError();
                }
            }
            IsLoading = false;
        }

        /// <summary>
        /// Shows an error message that the sever address was not found
        /// </summary>
        /// <returns></returns>
        public Task ShowServerAddressNotFoundError()
        {
            ContentDialog dialog = new ContentDialog();
            dialog.Title = Resources.DatafileViewModelWebDAVServerNotFound;
            dialog.Content = Resources.DatafileViewModelWebDAVServerNotFoundDesc;
            dialog.PrimaryButtonText = Resources.Confirm;
            return DialogService.ShowDialogAsync(dialog, new DialogParameters());
        }

        public Task ShowServerCredentialsError()
        {
            ContentDialog dialog = new ContentDialog();
            dialog.Title = Resources.DatafileViewModelWebDAVCredentialsError;
            dialog.Content = Resources.DatafileViewModelWebDAVCredentialsErrorDesc;
            dialog.PrimaryButtonText = Resources.Confirm;
            return DialogService.ShowDialogAsync(dialog, new DialogParameters());
        }

        public Task ShowServerMaintenanceError()
        {
            ContentDialog dialog = new ContentDialog();
            dialog.Title = Resources.DatafileViewModelWebDAVMaintenanceError;
            dialog.Content = Resources.DatafileViewModelWebDAVMaintenanceErrorDesc;
            dialog.PrimaryButtonText = Resources.Confirm;
            return DialogService.ShowDialogAsync(dialog, new DialogParameters());
        }

        public Task ShowServerNotInstalledError()
        {
            ContentDialog dialog = new ContentDialog();
            dialog.Title = Resources.DatafileViewModelWebDAVNotInstalledError;
            dialog.Content = Resources.DatafileViewModelWebDAVNotInstalledErrorDesc;
            dialog.PrimaryButtonText = Resources.Confirm;
            return DialogService.ShowDialogAsync(dialog, new DialogParameters());
        }

        private void CheckWebDAVInputs()
        {
            if (!string.IsNullOrEmpty(Username) && !string.IsNullOrEmpty(WebDAVPassword) && !string.IsNullOrEmpty(ServerAddress))
            {
                WebDAVCredentialsEntered = true;
                IsWebDAVCreationButtonEnable = true;
            }
            else
            {
                WebDAVCredentialsEntered = false;
                IsWebDAVCreationButtonEnable = false;
            }
        }

#endregion

#region GetSets

        public string ServerAddress
        {
            get => _serverAddress;
            set 
            { 
                if(SetProperty(ref _serverAddress, value))
                {
                    CheckWebDAVInputs();
                }
            }
        }

        public string Username
        {
            get => _username;
            set
            {
                if(SetProperty(ref _username, value))
                {
                    CheckWebDAVInputs();
                }
            }
        }

        public string WebDAVPassword
        {
            get => _webDAVPassword;
            set
            {
                if(SetProperty(ref _webDAVPassword, value))
                {
                    CheckWebDAVInputs();
                }
            }
        }

        public int SelectedIndex
        {
            get => _selectedIndex;
            set => SetProperty(ref _selectedIndex, value);
        }
        public StorageFile LocalStorageFile
        {
            get => _localStorageFile;
            set => SetProperty(ref _localStorageFile, value);
        }

        public StorageFolder LocalStorageFolder
        {
            get => _localStorageFolder;
            set => SetProperty(ref _localStorageFolder, value);
        }

        public string DateFileName
        {
            get => _dateFileName;
            set
            {
                if (SetProperty(ref _dateFileName, value))
                {
                    CheckInputs();
                }
            }
        }

        public bool DatafileBTNActive
        {
            get => _datafileBTNActive;
            set => SetProperty(ref _datafileBTNActive, value);
        }

        public string Password
        {
            get => _password;
            set
            {
                if(SetProperty(ref _password, value))
                {
                    CheckInputs();
                }
            }
        }

        public string PasswordRepeat
        {
            get => _passwordRepeat;
            set
            {
                SetProperty(ref _passwordRepeat, value);
                CheckInputs();
            }
        }
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public bool ShowError
        {
            get => _showError;
            set
            {
                if (SetProperty(ref _showError, value))
                {
                    OnPropertyChanged(nameof(ErrorVisibility));
                }
            }
        }

        public bool WebDAVIsSuccessLogin
        {
            get => _webDAVIsSuccessLogin;
            set => SetProperty(ref _webDAVIsSuccessLogin, value);
        }

        public bool SelectWebDAV
        {
            get => _selectWebDAV;
            set => SetProperty(ref _selectWebDAV, value);
        }

        public Visibility ErrorVisibility => ShowError ? Visibility.Visible : Visibility.Collapsed;

        public bool WebDAVDatafilePropertiesEnabled
        {
            get => _webDAVDatafilePropertiesEnabled;
            set => SetProperty(ref _webDAVDatafilePropertiesEnabled, value);
        }

        public bool WebDAVLoginRequiered
        {
            get => _webDAVLoginRequiered;
            set => SetProperty(ref _webDAVLoginRequiered, value);
        }

        public bool WebDAVDatafilePropertiesExpanded
        {
            get => _webDAVDatafilePropertiesExpanded;
            set => SetProperty(ref _webDAVDatafilePropertiesExpanded, value);
        }

        public WebDAVFileOrFolderModel ChoosenOneWebDAVFile
        {
            get => _choosenOneWebDAVFile;
            set => SetProperty(ref _choosenOneWebDAVFile, value);
        }

        public bool IsWebDAVCreationButtonEnable
        {
            get => _isWebDAVCreationButtonEnable;
            set => SetProperty(ref _isWebDAVCreationButtonEnable, value);
        }
        public bool WebDAVLoginError
        {
            get => _webDAVLoginError;
            set => SetProperty(ref _webDAVLoginError, value);
        }

        public bool WebDAVCredentialsEntered
        {
            get => _webDAVCredentialsEntered;
            set => SetProperty(ref _webDAVCredentialsEntered, value);
        }
        public bool IsWebDAVServerAddressValid 
        { 
            get => _isWebDAVServerAddressValid;
            set => SetProperty(ref _isWebDAVServerAddressValid, value);
        }

        /// <summary>
        /// True if the checked server reports itself as Nextcloud (via status.php Productname).
        /// </summary>
        public bool IsNextcloudServer
        {
            get => _isNextcloudServer;
            set => SetProperty(ref _isNextcloudServer, value);
        }

        public bool IsOwnCloudServer
        {
            get => _isOwnCloudServer;
            set => SetProperty(ref _isOwnCloudServer, value);
        }

        #endregion
    }
}
