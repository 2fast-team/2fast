using Project2FA.Controls;
using Project2FA.ViewModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

namespace Project2FA.UWP.Views
{

    public sealed partial class CreateNewLocalViewWelcomePage : Page
    {
        public WelcomePageViewModel ViewModel => DataContext as WelcomePageViewModel;
        public CreateNewLocalViewWelcomePage()
        {
            this.InitializeComponent();
            this.Loaded += CreateNewLocalViewWelcomePage_Loaded;
        }

        private void CreateNewLocalViewWelcomePage_Loaded(object sender, RoutedEventArgs e)
        {
            BTN_SetFolder.Focus(FocusState.Programmatic);
        }

        private void HLBTN_PasswordInfo(object sender, RoutedEventArgs e)
        {
            AutoCloseTeachingTip teachingTip = new AutoCloseTeachingTip
            {
                Target = sender as FrameworkElement,
                Title = Strings.Resources.NewDatafilePasswordInfoTitle,
                Subtitle = Strings.Resources.NewDatafilePasswordInfo,
                AutoCloseInterval = 8000,
                IsLightDismissEnabled = true,
                BorderBrush = new SolidColorBrush((Color)App.Current.Resources["SystemAccentColor"]),
                IsOpen = true,
            };
            RootGrid.Children.Add(teachingTip);
        }
    }
}
