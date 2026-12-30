using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Project2FA.Core;
using Project2FA.Repository.Models;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using WebDAVClient;
using System.Threading;
using System.Threading.Tasks;
using UNOversal.Ioc;
using UNOversal.Services.Dialogs;
using UNOversal.Services.Secrets;
using UNOversal.Services.Serialization;
using System.Windows.Input;

#if WINDOWS_UWP
using Windows.UI.Xaml;
using Project2FA.UWP;
#else
using Project2FA.UnoApp;
#endif

namespace Project2FA.ViewModels
{
    public partial class WebDAVAuthContentDialogViewModel : ObservableObject, IDialogInitialize
    {
        private string _errorMessage;
        private bool _isError;
        private bool _isSuccessFlag;
        private bool _isPollingEnabled;
        private bool _useEmbeddedWebView;
        private bool _autoStartFlowV2;
        private string _dialogTitle;
        private string _serverAddress;
        private Uri _url;
        public ICommand StartLoginFlowV2Command { get; }

        public WebDAVAuthContentDialogViewModel()
        {
            StartLoginFlowV2Command = new AsyncRelayCommand(StartLoginFlowV2CommandTask);
        }

        // ── init ────────────────────────────────────────────────────────────────
        public void Initialize(IDialogParameters parameters)
        {
            if (parameters.TryGetValue<string>("serverAddress", out var addr))
            {
                ServerAddress = addr.TrimEnd('/');
            }
            if (parameters.TryGetValue<bool>("autoStartFlowV2", out var autoStart))
            {
                AutoStartFlowV2 = autoStart;
                // Login Flow v2 is Nextcloud-only; ownCloud uses the embedded WebView (v1).
                UseEmbeddedWebView = !autoStart;
            }
            else
            {
                UseEmbeddedWebView = false; // Prefer Login Flow v2; embedded WebView is the legacy fallback.
            }

            if(parameters.TryGetValue<string>("IsOwnCloudServer", out var title))
            {
                DialogTitle = title;
            }

        }

        // ── react to mode changes ───────────────────────────────────────────────
        private void OnUseEmbeddedWebViewChanged(bool value)
        {
            if (value && !string.IsNullOrWhiteSpace(ServerAddress))
            {
                URL = new Uri(ServerAddress.TrimEnd('/') + "/index.php/login/flow");
            }
        }

        private void OnServerAddressChanged(string value)
        {
            if (UseEmbeddedWebView && !string.IsNullOrWhiteSpace(value))
            {
                URL = new Uri(value.TrimEnd('/') + "/index.php/login/flow");
            }
        }

        private void CheckCredentialsSecretVault()
        {

        }

        // ── Login Flow v2: initiate ─────────────────────────────────────────────
        public async Task StartLoginFlowV2CommandTask()
        {

            IsError = false;
            ErrorMessage = null;
            IsPollingFlag = false;
            IsSuccessFlag = false;
            OnPropertyChanged(nameof(IsPolling));
            OnPropertyChanged(nameof(IsPollingInverse));
            OnPropertyChanged(nameof(IsSuccess));

            if (string.IsNullOrWhiteSpace(ServerAddress))
            {
                IsError = true;
                ErrorMessage = Strings.Resources.WebDAVAuthServerAddressEmpty;
                return;
            }

            var initUrl = ServerAddress.TrimEnd('/') + "/index.php/login/v2";

            NextcloudLoginFlowV2Response flowResponse;
            try
            {
                using var http = CreateHttpClient();
                ConfigureHttpVersion(http);
                http.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
                var httpResponse = await http.PostAsync(initUrl, content: null);
                if (!httpResponse.IsSuccessStatusCode)
                {
                    // Login Flow v2 may be disabled on the server; fall back to the
                    // embedded WebView (Login Flow v1) so the user can still sign in.
                    UseEmbeddedWebView = true;
                    IsError = true;
                    ErrorMessage = string.Format(
                        Strings.Resources.WebDAVAuthFlowV2InitFailed,
                        (int)httpResponse.StatusCode);
                    return;
                }

                var json = await httpResponse.Content.ReadAsStringAsync();
                var serializer = App.Current.Container.Resolve<ISerializationService>();
                flowResponse = serializer.Deserialize<NextcloudLoginFlowV2Response>(json);
            }
            catch (Exception ex)
            {
                // Fall back to the embedded WebView (Login Flow v1) on init errors.
                UseEmbeddedWebView = true;
                IsError = true;
                ErrorMessage = ex.Message;
                return;
            }

            if (flowResponse?.Poll == null
                || string.IsNullOrEmpty(flowResponse.Login)
                || !Uri.TryCreate(flowResponse.Login, UriKind.Absolute, out var loginUri)
                || (loginUri.Scheme != Uri.UriSchemeHttp && loginUri.Scheme != Uri.UriSchemeHttps))
            {
                IsError = true;
                ErrorMessage = Strings.Resources.WebDAVAuthFlowV2InvalidResponse;
                return;
            }

            LoginUrl = loginUri.AbsoluteUri;
            IsPollingFlag = true;
            OnPropertyChanged(nameof(IsPolling));
            OnPropertyChanged(nameof(IsPollingInverse));

            try
            {
                if (!await Windows.System.Launcher.LaunchUriAsync(loginUri))
                {
                    IsError = true;
                    ErrorMessage = Strings.Resources.WebDAVAuthFlowV2BrowserLaunchFailed;
                }
            }
            catch (Exception ex)
            {
                IsError = true;
                ErrorMessage = $"{Strings.Resources.WebDAVAuthFlowV2BrowserLaunchFailed} {ex.Message}";
            }

            _pollCts?.Cancel();
            _pollCts = new CancellationTokenSource(TimeSpan.FromMinutes(5));
            await PollForCredentialsAsync(flowResponse.Poll.Endpoint, flowResponse.Poll.Token, _pollCts.Token);
        }

        private async Task PollForCredentialsAsync(string pollEndpoint, string token, CancellationToken ct)
        {
            var serializer = App.Current.Container.Resolve<ISerializationService>();
            var secretService = App.Current.Container.Resolve<ISecretService>();

            using var http = CreateHttpClient();
            ConfigureHttpVersion(http);
            http.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);

            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(2000, ct);

                    var reqBody = new FormUrlEncodedContent(new[]
                    {
                        new KeyValuePair<string, string>("token", token)
                    });
                    var resp = await http.PostAsync(pollEndpoint, reqBody, ct);

                    if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
                    {
                        // User has not yet completed the login – keep polling
                        continue;
                    }

                    if (resp.IsSuccessStatusCode)
                    {
                        var json = await resp.Content.ReadAsStringAsync();
                        var creds = serializer.Deserialize<NextcloudLoginFlowV2Credentials>(json);
                        if (creds != null && !string.IsNullOrEmpty(creds.AppPassword))
                        {
                            // Persist credentials in the same slots used by CheckLoginAsync
                            var server = string.IsNullOrEmpty(creds.Server) ? ServerAddress : creds.Server;
                            secretService.Helper.WriteSecret(Constants.ContainerName, "WDPassword", creds.AppPassword);
                            secretService.Helper.WriteSecret(Constants.ContainerName, "WDUsername", creds.LoginName);
                            secretService.Helper.WriteSecret(Constants.ContainerName, "WDServerAddress", server);
                            // Keep ServerAddress in sync so callers can read it back
                            ServerAddress = server;
                            IsPollingFlag = false;
                            IsError = false;
                            ErrorMessage = null;
                            IsSuccessFlag = true;
                            OnPropertyChanged(nameof(IsPolling));
                            OnPropertyChanged(nameof(IsPollingInverse));
                            OnPropertyChanged(nameof(IsSuccess));
                            // TODO auto hide the dialog
                            return;
                        }
                    }

                    IsPollingFlag = false;
                    OnPropertyChanged(nameof(IsPolling));
                    OnPropertyChanged(nameof(IsPollingInverse));
                    IsError = true;
                    ErrorMessage = string.Format(
                        Strings.Resources.WebDAVAuthFlowV2PollFailed,
                        (int)resp.StatusCode);
                    return;
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    IsPollingFlag = false;
                    OnPropertyChanged(nameof(IsPolling));
                    OnPropertyChanged(nameof(IsPollingInverse));
                    IsError = true;
                    ErrorMessage = ex.Message;
                    return;
                }
            }

            IsPollingFlag = false;
            OnPropertyChanged(nameof(IsPolling));
            OnPropertyChanged(nameof(IsPollingInverse));
            if (!IsSuccessFlag)
            {
                IsError = true;
                ErrorMessage = Strings.Resources.WebDAVAuthFlowV2Timeout;
            }
        }

        /// <summary>
        /// Creates an HttpClient that prefers HTTP/2 and tries all resolved IP addresses in
        /// parallel (Happy Eyeballs style), so an unreachable IPv6 address does not delay the
        /// connection by several seconds.
        /// </summary>
        private static HttpClient CreateHttpClient()
        {
#if NET5_0_OR_GREATER
            var handler = new SocketsHttpHandler
            {
                ConnectCallback = HappyEyeballsConnect.ConnectAsync
            };
            return new HttpClient(handler);
#else
            return new HttpClient();
#endif
        }

        private static void ConfigureHttpVersion(HttpClient http)
        {
#if NET5_0_OR_GREATER
            http.DefaultRequestVersion = HttpVersion.Version20;
            http.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower;
#endif
            http.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            http.DefaultRequestHeaders.Add("OCS-APIREQUEST", "true");
        }

        private static string UserAgent => $"2fast/{Environment.MachineName}";

        public void CancelPolling()
        {
            _pollCts?.Cancel();
            IsPollingFlag = false;
            OnPropertyChanged(nameof(IsPolling));
            OnPropertyChanged(nameof(IsPollingInverse));
        }

#region Get_Set
        /// <summary>
        /// True when the caller detected a Nextcloud server and the external
        /// Login Flow v2 should start automatically once the dialog is shown.
        /// </summary>
        public bool AutoStartFlowV2
        {
            get => _autoStartFlowV2;
            set => SetProperty(ref _autoStartFlowV2, value);
        }


        public bool UseEmbeddedWebView
        {
            get => _useEmbeddedWebView;
            set
            {
                if (SetProperty(ref _useEmbeddedWebView, value))
                {
                    OnUseEmbeddedWebViewChanged(value);
                    OnPropertyChanged(nameof(IsFlowV2));
                    OnPropertyChanged(nameof(IsFlowV2Inverse));
                }
            }
        }


        public bool IsPollingFlag
        {
            get => _isPollingEnabled;
            set => SetProperty(ref _isPollingEnabled, value);
        }

        public bool IsPollingInverseFlag
        {
            get => !_isPollingEnabled;
            set => SetProperty(ref _isPollingEnabled, !value);
        }



        public bool IsSuccessFlag
        {
            get => _isSuccessFlag;
            set
            {
                if (SetProperty(ref _isSuccessFlag, value))
                {
                    OnPropertyChanged(nameof(IsSuccess));
                    OnPropertyChanged(nameof(IsSuccessInverse));
                }
            }
        }


        public bool IsError
        {
            get => _isError;
            set => SetProperty(ref _isError, value);
        }


        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }


        public string ServerAddress
        {
            get => _serverAddress;
            set => SetProperty(ref _serverAddress, value);
        }

        private string _loginUrl;
        public string LoginUrl
        {
            get => _loginUrl;
            set
            {
                if (SetProperty(ref _loginUrl, value))
                {
                    OnServerAddressChanged(value);
                }
            }
        }

        // v1 WebView2 source

        public Uri URL
        {
            get => _url;
            private set => SetProperty(ref _url, value);
        }

        public string DialogTitle
        {
            get => _dialogTitle;
            set => SetProperty(ref _dialogTitle, value);
        }

        // cancellation for the poll loop
        private CancellationTokenSource _pollCts;

        // ── Computed state properties used by x:Bind in XAML ────────────────────
        public bool IsFlowV2 => UseEmbeddedWebView ? false : true;
        public bool IsFlowV2Inverse => UseEmbeddedWebView ? true : false;
        public bool IsPolling => IsPollingFlag ? true : false;
        public bool IsPollingInverse => IsPollingFlag ? false : true;
        public bool IsSuccess => IsSuccessFlag ? true : false;
        public bool IsSuccessInverse => !IsSuccessFlag;

        // ── bool inverse of IsPollingFlag (safe for IsEnabled bindings) ─────────
        public bool IsNotPolling => !IsPollingFlag;

#endregion
    }
}