using Project2FA.Services;
using Project2FA.Shared.Models;
using Project2FA.ViewModels;
using System.Threading.Tasks;
using UNOversal.Navigation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace Project2FA.UWP.Views
{
    public sealed partial class WelcomePage : Page
    {
        public WelcomePageViewModel ViewModel => DataContext as WelcomePageViewModel;
        public WelcomePage()
        {
            this.InitializeComponent();
            this.Loaded += WelcomePage_Loaded;
        }

        private void WelcomePage_Loaded(object sender, RoutedEventArgs e)
        {
            App.ShellPageInstance.SetTitleBarAsDraggable(); //TODO check workaround
            App.ShellPageInstance.ShellViewInternal.Header = ViewModel;
            App.ShellPageInstance.ShellViewInternal.HeaderTemplate = ShellHeaderTemplate;
            if (System.Diagnostics.Debugger.IsAttached || SettingsService.Instance.PrideMonthDesign)
            {
                PageStaticBackgroundBorder.Visibility = Visibility.Visible;
                PageImageBackgroundBorder.Visibility = Visibility.Collapsed;
            }
            ViewModel.InitialNavigationService = NavigationFactory.Create(InitialNavigationFrame);
            _ = LoadInitialView();
        }

        private async Task LoadInitialView()
        {
            await ViewModel.ShowInitialView();
        }

        private void InitialNavigationFrame_Navigated(object sender, Windows.UI.Xaml.Navigation.NavigationEventArgs e)
        {

        }

        private async void NavigationBreadcrumbBar_ItemClicked(Microsoft.UI.Xaml.Controls.BreadcrumbBar sender, Microsoft.UI.Xaml.Controls.BreadcrumbBarItemClickedEventArgs args)
        {
            if (args.Item is BreadcrumbNavigationModel item)
            {
                await ViewModel.NavigateBackToBreadcrumbItem(item);
            }

        }
    }
}
