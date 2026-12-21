using Project2FA.ViewModels;
using Windows.UI.Xaml.Controls;

namespace Project2FA.UWP.Views
{

    public sealed partial class CreateNewWebDAVViewWelcomePage : Page
    {
        public WelcomePageViewModel ViewModel => DataContext as WelcomePageViewModel;
        public CreateNewWebDAVViewWelcomePage()
        {
            this.InitializeComponent();
        }
    }
}
