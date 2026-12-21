using Microsoft.Web.WebView2.Core;
using Project2FA.ViewModels;
using System;
using System.ComponentModel;
using Windows.System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace Project2FA.UWP.Views
{
    public sealed partial class WebDAVAuthContentDialog : ContentDialog
    {
        private Uri _filteredLoginUri;
        private bool _webViewInitializationStarted;

        public WebDAVAuthContentDialogViewModel ViewModel => DataContext as WebDAVAuthContentDialogViewModel;

        public WebDAVAuthContentDialog()
        {
            this.InitializeComponent();
            this.Loaded += WebDAVAuthContentDialog_Loaded;
        }

        private async void WebDAVAuthContentDialog_Loaded(object sender, RoutedEventArgs e)
        {
            // Only initialize WebView2 when the embedded (v1) mode is active
            if (LoginWebView.Visibility == Visibility.Visible)
            {
                await InitializeWebView2Async();
            }

            ViewModel.PropertyChanged += ViewModel_PropertyChanged;

            // Nextcloud: start the external Login Flow v2 automatically.
            if (ViewModel != null && ViewModel.AutoStartFlowV2
                && ViewModel.StartLoginFlowV2Command.CanExecute(null))
            {
                ViewModel.StartLoginFlowV2Command.Execute(null);
            }
        }

        private void ViewModel_PropertyChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(WebDAVAuthContentDialogViewModel.URL)
                && LoginWebView.CoreWebView2 != null)
            {
                NavigateToLoginUrl(ViewModel.URL);
            }
            else if (args.PropertyName == nameof(WebDAVAuthContentDialogViewModel.IsFlowV2Inverse)
                && LoginWebView.Visibility == Visibility.Visible)
            {
                _ = InitializeWebView2Async();
            }
        }

        private async System.Threading.Tasks.Task InitializeWebView2Async()
        {
            if (_webViewInitializationStarted)
            {
                return;
            }

            _webViewInitializationStarted = true;
            await LoginWebView.EnsureCoreWebView2Async();
            LoginWebView.CoreWebView2.WebResourceRequested += CoreWebView2_WebResourceRequested;
            NavigateToLoginUrl(ViewModel?.URL);
        }

        private void NavigateToLoginUrl(Uri url)
        {
            if (_filteredLoginUri != null)
            {
                LoginWebView.CoreWebView2.RemoveWebResourceRequestedFilter(
                    _filteredLoginUri.ToString(), CoreWebView2WebResourceContext.Document);
            }

            _filteredLoginUri = url;
            if (url == null)
            {
                return;
            }

            LoginWebView.CoreWebView2.AddWebResourceRequestedFilter(
                url.ToString(), CoreWebView2WebResourceContext.Document);
            LoginWebView.Source = url;
        }

        private void CoreWebView2_WebResourceRequested(CoreWebView2 sender, CoreWebView2WebResourceRequestedEventArgs args)
        {
            if (args.ResourceContext != CoreWebView2WebResourceContext.Document)
                return;

            args.Request.Headers.SetHeader("OCS-APIREQUEST", "true");
        }

        /// <summary>
        /// Called by the "Open login in browser" HyperlinkButton – launches the Nextcloud
        /// Login Flow v2 URL in the default system browser.
        /// </summary>
        private async void OpenBrowserButton_Click(object sender, RoutedEventArgs e)
        {
            var url = ViewModel?.LoginUrl;
            if (!string.IsNullOrEmpty(url))
            {
                await Launcher.LaunchUriAsync(new Uri(url));
            }
        }

        private void ContentDialog_CloseButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            ViewModel?.CancelPolling();
        }
    }
}