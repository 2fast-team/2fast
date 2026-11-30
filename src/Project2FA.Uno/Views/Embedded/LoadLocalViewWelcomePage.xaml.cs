using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Project2FA.Controls;
using Project2FA.UnoApp;
using Project2FA.ViewModels;
using Windows.UI;

namespace Project2FA.Uno.Views
{
    public sealed partial class LoadLocalViewWelcomePage : Page
    {
        private WelcomePageViewModel ViewModel => (WelcomePageViewModel)DataContext;

        public LoadLocalViewWelcomePage()
        {
            InitializeComponent();
        }

        private void HLBTN_PasswordInfo(object sender, RoutedEventArgs e)
        {
            var teachingTip = new AutoCloseTeachingTip
            {
                Target = sender as FrameworkElement,
                Subtitle = Strings.Resources.UseDatafilePasswordInfo,
                AutoCloseInterval = 8000,
                IsLightDismissEnabled = true,
                BorderBrush = new SolidColorBrush((Color)App.Current.Resources["SystemAccentColor"]),
                IsOpen = true,
            };

            RootGrid.Children.Add(teachingTip);
        }

        private async void PB_LocalPassword_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter && !string.IsNullOrEmpty(ViewModel.LoadFileViewModel.Password))
            {
                await ViewModel.LoadFileViewModel.SetAndCheckLocalDatafile();
            }
        }
    }
}