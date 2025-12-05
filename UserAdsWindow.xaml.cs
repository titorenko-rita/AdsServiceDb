using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using AdsServiceDb;

namespace AdsServiceDb
{
    public partial class UserAdsWindow : Window
    {
        private readonly Entities _context = new Entities();
        private readonly Users _currentUser;

        private List<AdViewModel> _userAds = new List<AdViewModel>();

        public UserAdsWindow(Users user)
        {
            InitializeComponent();
            _currentUser = user;

            Title = $"Мои объявления — {_currentUser.FullName}";
            LoadUserAds();
        }

        /// <summary>
        /// Загрузка объявлений текущего пользователя
        /// </summary>
        private void LoadUserAds()
        {
            var ads = _context.Ads
                .Where(a => a.UserID == _currentUser.UserID)
                .ToList();

            _userAds = ads.Select(a => new AdViewModel
            {
                AdID = a.AdID,
                Title = a.Title,
                Description = a.Description,
                PublishDate = a.PublishDate,
                Price = a.Price,
                CityID = a.CityID,
                CategoryID = a.CategoryID,
                AdTypeID = a.AdTypeID,
                StatusID = a.StatusID,
                CityName = a.Cities?.CityName,
                CategoryName = a.Categories?.CategoryName,
                AdTypeName = a.AdTypes?.AdTypeName,
                StatusName = a.AdStatuses?.AdStatusName
            }).ToList();

            UserAdsGrid.ItemsSource = _userAds;
        }


        /// -----------------------------
        /// КНОПКИ
        /// -----------------------------

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var form = new EditAdWindow(_currentUser, null);
            form.ShowDialog();
            LoadUserAds();
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = UserAdsGrid.SelectedItem as AdViewModel;
            if (selected == null)
            {
                MessageBox.Show("Выберите объявление для редактирования.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }


            var form = new EditAdWindow(_currentUser, selected.AdID);
            form.ShowDialog();
            LoadUserAds();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = UserAdsGrid.SelectedItem as AdViewModel;
            if (selected == null)
            {
                MessageBox.Show("Выберите объявление для удаления.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }


            if (MessageBox.Show("Вы уверены, что хотите удалить объявление?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                var ad = _context.Ads.FirstOrDefault(a => a.AdID == selected.AdID);
                if (ad != null)
                {
                    _context.Ads.Remove(ad);
                    _context.SaveChanges();
                    LoadUserAds();
                }
            }
        }

        private void FinishedAdsButton_Click(object sender, RoutedEventArgs e)
        {
            var win = new FinishedAdsWindow(_currentUser);
            win.ShowDialog();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }


        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _context.Dispose();
        }
    }
}
