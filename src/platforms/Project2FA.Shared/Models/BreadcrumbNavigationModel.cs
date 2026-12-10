using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Text;

namespace Project2FA.Shared.Models
{
    public partial class BreadcrumbNavigationModel : ObservableObject
    {
        private string _name;
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }
        private Type _pageType;
        public Type PageType
        {
            get => _pageType;
            set => SetProperty(ref _pageType, value);
        }
    }
}
