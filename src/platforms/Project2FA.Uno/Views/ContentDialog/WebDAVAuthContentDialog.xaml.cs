using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Project2FA.ViewModels;
using System;
using Windows.System;

namespace Project2FA.Uno.Views;

public sealed partial class WebDAVAuthContentDialog : ContentDialog
{
    private bool _autoStartFlowV2Started;

    public WebDAVAuthContentDialogViewModel ViewModel => DataContext as WebDAVAuthContentDialogViewModel;

    public WebDAVAuthContentDialog()
    {
        this.InitializeComponent();
        // Refresh x:Bind when the DataContext changes.
        DataContextChanged += (s, e) =>
        {
            Bindings.Update();
            TryAutoStartFlowV2();
        };
        Loaded += WebDAVAuthContentDialog_Loaded;
    }

    private void WebDAVAuthContentDialog_Loaded(object sender, RoutedEventArgs e)
    {
        TryAutoStartFlowV2();
    }

    /// <summary>
    /// Nextcloud: start the external Login Flow v2 automatically once the
    /// dialog and its view model are ready.
    /// </summary>
    private void TryAutoStartFlowV2()
    {
        if (_autoStartFlowV2Started)
        {
            return;
        }
        if (ViewModel is { AutoStartFlowV2: true } viewModel
            && viewModel.StartLoginFlowV2Command.CanExecute(null))
        {
            _autoStartFlowV2Started = true;
            viewModel.StartLoginFlowV2Command.Execute(null);
        }
    }

    /// <summary>
    /// Opens the Nextcloud Login Flow v2 URL in the default system browser.
    /// On Linux/Desktop this uses xdg-open via Uno's Launcher implementation.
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
