using System.Windows.Input;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using UNOversal.Services.Dialogs;
using UNOversal.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System;
using Project2FA.Shared.Models;
using Project2FA.Services;
using UNOversal.Ioc;
using UNOversal.Services.File;
using UNOversal.Services.Serialization;
using UNOversal.Services.Logging;
using UNOversal.Services.Network;
using UNOversal.Services.Secrets;

#if WINDOWS_UWP
using Project2FA.UWP;
using Project2FA.UWP.Views;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media.Animation;
#else
using Project2FA.UnoApp;
using Project2FA.Uno.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
#endif

namespace Project2FA.ViewModels
{
#if !WINDOWS_UWP
    [Bindable]
#endif
    public partial class WelcomePageViewModel : ObservableObject
    {
        //IDialogService _dialogService { get; set; }
        //INavigationService _navigationService { get; set; }

        public INavigationService InitialNavigationService { get; internal set; }
        
        public ICommand TutorialCommand { get; private set; }

        public ICommand InitialNewCommand { get; private set; }

        public ICommand InitialLoadCommand { get; private set; }
        public ICommand SelectLoadLocalCommand { get; private set; }

        public ICommand SelectLoadWebDAVCommand { get; private set; }

        public ICommand SelectNewLocalCommand { get; private set; }

        public ICommand SelectNewWebDAVCommand { get; private set; }

        public ObservableCollection<BreadcrumbNavigationModel> BreadcrumbNavigationList { get; private set; } = new ObservableCollection<BreadcrumbNavigationModel>();

        public NewDataFilePageViewModel NewFileViewModel;

        public LoadDataFilePageViewModel LoadFileViewModel;

        public WelcomePageViewModel()
        {
            //_dialogService = App.Current.Container.Resolve<IDialogService>();
            //_navigationService = navigationService ?? throw new System.ArgumentNullException(nameof(navigationService));

            NewFileViewModel = new NewDataFilePageViewModel(
                App.Current.Container.Resolve<IFileService>(),
                App.Current.Container.Resolve<IDialogService>(),
                App.ShellPageInstance.ViewModel.NavigationService,
                App.Current.Container.Resolve<ISerializationService>(),
                App.Current.Container.Resolve<ISecretService>(),
                App.Current.Container.Resolve<ILoggingService>());

            LoadFileViewModel = new LoadDataFilePageViewModel(
                App.Current.Container.Resolve<IFileService>(),
                App.Current.Container.Resolve<ISerializationService>(),
                App.Current.Container.Resolve<ISerializationCryptoService>(),
                App.Current.Container.Resolve<INetworkService>(),
                App.ShellPageInstance.ViewModel.NavigationService,
                App.Current.Container.Resolve<ISecretService>(),
                App.Current.Container.Resolve<IDialogService>(),
                App.Current.Container.Resolve<ILoggingService>());

            // disable the navigation to other pages
            App.ShellPageInstance.ViewModel.NavigationIsAllowed = false;

            BreadcrumbNavigationList.Add(new BreadcrumbNavigationModel { Name = Strings.Resources.WelcomePageBreadcrumbStart, PageType = typeof(InitialViewWelcomePage) });


            InitialNewCommand = new AsyncRelayCommand(InitialNewCommandTask);

            InitialLoadCommand = new AsyncRelayCommand(InitialLoadCommandTask);

            SelectNewLocalCommand = new AsyncRelayCommand(SelectNewLocalCommandTask);

            SelectNewWebDAVCommand = new AsyncRelayCommand(SelectNewWebDAVCommandTask);

            SelectLoadLocalCommand = new AsyncRelayCommand(SelectLoadLocalCommandTask);

            SelectLoadWebDAVCommand = new AsyncRelayCommand(SelectLoadWebDAVCommandTask);

            //ShowInitialView();
        }



        #region Breadcrumb Navigation
        /// <summary>
        /// Removes other breadcrumb entries and navigates to the specified breadcrumb item.
        /// </summary>
        /// <param name="item">The breadcrumb item to navigate to.</param>
        /// <returns>A task that represents the asynchronous navigation operation.</returns>
        internal async Task NavigateBackToBreadcrumbItem(BreadcrumbNavigationModel item)
        {
            for (int i = BreadcrumbNavigationList.Count; i > 0; i--)
            {
                if (BreadcrumbNavigationList[i - 1] != item)
                {
                    BreadcrumbNavigationList.Remove(BreadcrumbNavigationList[i - 1]);
                }
                else
                {
                    break;
                }
            }
            NewFileViewModel.SelectWebDAV = false;
            await InitialNavigationService.NavigateAsync(item.PageType.Name, new NavigationParameters(), new SlideNavigationTransitionInfo() { Effect = SlideNavigationTransitionEffect.FromRight });
        }

        /// <summary>
        /// Navigates to the initial welcome page using a drill-in transition.
        /// </summary>
        /// <returns>A task that represents the asynchronous navigation operation.</returns>
        internal async Task ShowInitialView()
        {
            await InitialNavigationService.NavigateAsync(nameof(InitialViewWelcomePage), new NavigationParameters(), new DrillInNavigationTransitionInfo());
        }

        private async Task NavigateForward(string name, Type pageType)
        {
            await InitialNavigationService.NavigateAsync(pageType.Name, new NavigationParameters(), new SlideNavigationTransitionInfo() { Effect = SlideNavigationTransitionEffect.FromLeft });
            BreadcrumbNavigationList.Add(new BreadcrumbNavigationModel { Name = name, PageType = pageType});
        }

        /// <summary>
        /// Navigates to the load welcome page and adds it to the breadcrumb navigation list.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation.</returns>
        private async Task InitialLoadCommandTask()
        {
            await NavigateForward(Strings.Resources.WelcomePageBreadcrumbLoad, typeof(SelectLoadViewWelcomePage));
        }


        /// <summary>
        /// Navigates to the new welcome page and adds it to the breadcrumb navigation list.
        /// </summary>
        /// <returns>A task representing the asynchronous navigation and breadcrumb update.</returns>
        private async Task InitialNewCommandTask()
        {
            await NavigateForward(Strings.Resources.WelcomePageBreadcrumbNew, typeof(SelectNewViewWelcomePage));
        }

        private async Task SelectNewLocalCommandTask()
        {
            await NavigateForward(Strings.Resources.WelcomePageBreadcrumbNewLocal, typeof(CreateNewLocalViewWelcomePage));
        }

        private async Task SelectNewWebDAVCommandTask()
        {
            NewFileViewModel.SelectWebDAV = true;
            await NavigateForward(Strings.Resources.WelcomePageBreadcrumbNewWebDAV, typeof(CreateNewWebDAVViewWelcomePage));
        }

        private async Task SelectLoadWebDAVCommandTask()
        {
            NewFileViewModel.SelectWebDAV = true;
            await NavigateForward(Strings.Resources.WelcomePageBreadcrumbLoadWebDAV, typeof(LoadWebDAVViewWelcomePage));
        }

        private async Task SelectLoadLocalCommandTask()
        {
            if (await LoadFileViewModel.UseExistDatafile())
            {
                await NavigateForward(Strings.Resources.WelcomePageBreadcrumbLoadLocal, typeof(LoadLocalViewWelcomePage));
            }
        }

        #endregion
    }
}