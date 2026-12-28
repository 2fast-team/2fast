using Project2FA.ViewModels;

namespace Project2FA.Uno.Views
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
