using Project2FA.Services;
using Project2FA.Services.Enums;
using Project2FA.Utils;
using Project2FA.ViewModels;
using Windows.ApplicationModel.Core;
using Windows.System;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
#if WINDOWS_UWP && NET10_0_OR_GREATER
using WinRT;
#endif

namespace Project2FA.UWP.Views
{
    public sealed partial class LoginPage : Page
    {
        readonly LoginPageViewModel ViewModel = new LoginPageViewModel();
        readonly bool _isLogout;
        public LoginPage(bool isLogout = false)
        {
            this.InitializeComponent();
            _isLogout = isLogout;
            this.Loaded += LoginPage_Loaded;
        }
#if WINDOWS_UWP && NET10_0_OR_GREATER
        [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
#endif
        private void LoginPage_Loaded(object sender, RoutedEventArgs e)
        {
            CoreApplicationViewTitleBar coreTitleBar = CoreApplication.GetCurrentView().TitleBar;
            coreTitleBar.IsVisibleChanged -= CoreTitleBar_IsVisibleChanged;
            coreTitleBar.IsVisibleChanged += CoreTitleBar_IsVisibleChanged;
            // Set XAML element as a draggable region.
            Window.Current.SetTitleBar(AppTitleBar);

            // Register a handler for when the size of the overlaid caption control changes.
            // For example, when the app moves to a screen with a different DPI.
            coreTitleBar.LayoutMetricsChanged += CoreTitleBar_LayoutMetricsChanged;
            if (WindowDisplayInfo.GetForCurrentView() == WindowDisplayMode.FullScreenTabletMode)
            {
                AppTitleBar.Visibility = Visibility.Collapsed;
            }

            ViewModel.IsLogout = _isLogout;
            if (SettingsService.Instance.UseRoundCorner)
            {
                App.Current.Resources["ControlCornerRadius"] = new CornerRadius(4, 4, 4, 4);
                App.Current.Resources["OverlayCornerRadius"] = new CornerRadius(8, 8, 8, 8);
            }
            else
            {
                App.Current.Resources["ControlCornerRadius"] = new CornerRadius(0);
                App.Current.Resources["OverlayCornerRadius"] = new CornerRadius(0);
            }
            switch (SettingsService.Instance.AppTheme)
            {
                case Theme.System:
                    if (SettingsService.Instance.OriginalAppTheme == ApplicationTheme.Dark)
                    {
                        ((FrameworkElement)Window.Current.Content).RequestedTheme = ElementTheme.Light;
                        ((FrameworkElement)Window.Current.Content).RequestedTheme = ElementTheme.Dark;
                    }
                    else
                    {
                        ((FrameworkElement)Window.Current.Content).RequestedTheme = ElementTheme.Dark;
                        ((FrameworkElement)Window.Current.Content).RequestedTheme = ElementTheme.Light;
                    }
                    break;
                case Theme.Dark:
                    ((FrameworkElement)Window.Current.Content).RequestedTheme = ElementTheme.Light;
                    ((FrameworkElement)Window.Current.Content).RequestedTheme = ElementTheme.Dark;
                    break;
                case Theme.Light:
                    ((FrameworkElement)Window.Current.Content).RequestedTheme = ElementTheme.Dark;
                    ((FrameworkElement)Window.Current.Content).RequestedTheme = ElementTheme.Light;
                    break;
                default:
                    break;
            }
            if (System.Diagnostics.Debugger.IsAttached && !SettingsService.Instance.FontRainDesign || SettingsService.Instance.PrideMonthDesign)
            {
                PageStaticBackgroundBorder.Visibility = Visibility.Visible;
                PageImageBackgroundBorder.Visibility = Visibility.Collapsed;
            }

            if (SettingsService.Instance.FontRainDesign)
            {
                PageDynamicBackground.Visibility = Visibility.Visible;
                PageImageBackgroundBorder.Visibility = Visibility.Collapsed;
                DetailFirstShadowPanel.Visibility = Visibility.Collapsed;
            }
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
            ViewModel.CheckCapabilityWindowsHello();
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
            if (ViewModel.IsLogout)
            {
                CoreTitleBar_LayoutMetricsChanged(CoreApplication.GetCurrentView().TitleBar, null);
            }
            PB_MainPasswordBox.Focus(FocusState.Programmatic);
        }

        private void LoginKeydownCheckEnterSubmit(object sender, KeyRoutedEventArgs e)
        {
            UpdateCapsLockWarning();
            ViewModel.LoginWithEnterKeyDown(e);
        }

        private void LoginPasswordBox_KeyUp(object sender, KeyRoutedEventArgs e)
        {
            UpdateCapsLockWarning();
        }

        private void LoginPasswordBox_GotFocus(object sender, RoutedEventArgs e)
        {
            UpdateCapsLockWarning();
        }

        private void LoginPasswordBox_LostFocus(object sender, RoutedEventArgs e)
        {
            SP_CapsLockWarning.Visibility = Visibility.Collapsed;
        }

        private void UpdateCapsLockWarning()
        {
            var keyState = Window.Current.CoreWindow.GetKeyState(VirtualKey.CapitalLock);
            SP_CapsLockWarning.Visibility =
                (keyState & CoreVirtualKeyStates.Locked) == CoreVirtualKeyStates.Locked
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        private void CoreTitleBar_LayoutMetricsChanged(CoreApplicationViewTitleBar sender, object args)
        {
            UpdateTitleBarLayout(sender);
        }

        private void UpdateTitleBarLayout(CoreApplicationViewTitleBar coreTitleBar)
        {
            // Update title bar control size as needed to account for system size changes.
            AppTitleBar.Height = coreTitleBar.Height;
            // Get the size of the caption controls area and back button 
            // (returned in logical pixels), and move your content around as necessary.
            const int smallLeftIndent = 12; // largeLeftIndent = 24;

            AppTitle.TranslationTransition = new Vector3Transition();
            AppTitle.Translation = new System.Numerics.Vector3(smallLeftIndent + (float)coreTitleBar.SystemOverlayLeftInset, 0, 0);
        }

        private void CoreTitleBar_IsVisibleChanged(CoreApplicationViewTitleBar sender, object args)
        {
            AppTitleBar.Visibility = sender.IsVisible ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
