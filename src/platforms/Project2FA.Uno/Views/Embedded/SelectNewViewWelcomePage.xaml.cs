using Project2FA.ViewModels;

namespace Project2FA.Uno.Views
{
    public sealed partial class SelectNewViewWelcomePage : Page
    {
        public WelcomePageViewModel ViewModel => DataContext as WelcomePageViewModel;
        public SelectNewViewWelcomePage()
        {
            this.InitializeComponent();
        }
    }
}
