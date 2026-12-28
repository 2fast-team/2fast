using Microsoft.UI.Xaml.Controls;
using Project2FA.Controls;
using Project2FA.ViewModels;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

#if WINDOWS_UWP && NET10_0_OR_GREATER
using WinRT;
#endif

namespace Project2FA.UWP.Views
{
    public sealed partial class LoadLocalViewWelcomePage : Page
    {
        public WelcomePageViewModel ViewModel => DataContext as WelcomePageViewModel;
        public LoadLocalViewWelcomePage()
        {
            this.InitializeComponent();
        }

#if WINDOWS_UWP && NET10_0_OR_GREATER
        [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
#endif
        private void HLBTN_PasswordInfo(object sender, Windows.UI.Xaml.RoutedEventArgs e)
        {
            TeachingTip teachingTip = new TeachingTip
            {
                Target = sender as FrameworkElement,
                Subtitle = Strings.Resources.UseDatafilePasswordInfo,
                IsLightDismissEnabled = true,
                BorderBrush = new SolidColorBrush((Color)App.Current.Resources["SystemAccentColor"]),
                IsOpen = true,
            };
            RootGrid.Children.Add(teachingTip);
        }

        private async void PB_LocalPassword_KeyDown(object sender, Windows.UI.Xaml.Input.KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter && !string.IsNullOrEmpty(ViewModel.LoadFileViewModel.Password))
            {
                await ViewModel.LoadFileViewModel.SetAndCheckLocalDatafile();
            }
        }
    }
}
