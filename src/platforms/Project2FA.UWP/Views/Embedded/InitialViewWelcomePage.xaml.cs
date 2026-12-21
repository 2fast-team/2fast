using Project2FA.ViewModels;
using Windows.UI.Xaml.Controls;


namespace Project2FA.UWP.Views
{

    public sealed partial class InitialViewWelcomePage : Page
    {
        public WelcomePageViewModel ViewModel => DataContext as WelcomePageViewModel;
        public InitialViewWelcomePage()
        {
            this.InitializeComponent();
        }
    }
}
