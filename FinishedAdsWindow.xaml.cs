using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using AdsServiceDb;

namespace AdsServiceDb
{
    public partial class FinishedAdsWindow : Window
    {
        private readonly Entities _context = new Entities();
        private readonly Users _currentUser;

        private List<AdViewModel> _finishedAds = new List<AdViewModel>();

        public FinishedAdsWindow(Users user)
        {
            InitializeComponent();
            _currentUser = user;

            Title = $"Завершённые объявления — {_currentUser.FullName}";

            LoadFinishedAds();
        }

        /// <summary>
        /// Загрузка завершённых объявлений пользователя
        /// </summary>
        private void LoadFinishedAds()
        {
            var ads = _context.Ads
                .Where(a => a.UserID == _currentUser.UserID &&
                            a.AdStatuses.AdStatusName == "Завершено")
                .ToList();

            _finishedAds = ads.Select(a => new AdViewModel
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

            FinishedAdsGrid.ItemsSource = _finishedAds;

            // Рассчёт общей прибыли
            int totalProfit = _finishedAds.Sum(a => a.Price ?? 0);

            TotalProfitText.Text = $"Общая прибыль: {totalProfit} ₽";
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
