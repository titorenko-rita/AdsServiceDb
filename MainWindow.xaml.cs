using System;
using System.Collections.Generic;
using System.Data.Entity; // Для Include в EF 5
using System.IO;
using System.Linq;
using System.Windows;
using AdsServiceDb; // пространство имён модели

namespace AdsServiceDb
{
    public partial class MainWindow : Window
    {
        // Контекст EF. Если у тебя другое имя – поменяй здесь.
        private readonly Entities _context = new Entities();

        // Кэш всех объявлений, чтобы не ходить в базу при каждом фильтре
        private List<AdViewModel> _allAds = new List<AdViewModel>();

        // Путь к заглушке (картинка из ресурсов проекта)
        private readonly string _placeholderImagePath;

        public MainWindow()
        {
            InitializeComponent();

            // Пусть заглушка лежит в папке Images внутри каталога приложения
            _placeholderImagePath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Images",
                "no-image.png");

            LoadFilterData();
            LoadAds();
            ApplyFilters(); // по умолчанию, например, только "Активно"
        }

        /// <summary>
        /// Загрузка данных для комбобоксов (города, категории, типы, статусы)
        /// </summary>
        private void LoadFilterData()
        {
            try
            {
                // Города
                var cities = _context.Cities
                    .OrderBy(c => c.CityName)
                    .ToList();

                cities.Insert(0, new Cities
                {
                    CityID = 0,
                    CityName = "Все города"
                });

                CityComboBox.ItemsSource = cities;
                CityComboBox.SelectedIndex = 0;

                // Категории
                var categories = _context.Categories
                    .OrderBy(c => c.CategoryName)
                    .ToList();

                categories.Insert(0, new Categories
                {
                    CategoryID = 0,
                    CategoryName = "Все категории"
                });

                CategoryComboBox.ItemsSource = categories;
                CategoryComboBox.SelectedIndex = 0;

                // Типы объявлений
                var adTypes = _context.AdTypes
                    .OrderBy(t => t.AdTypeName)
                    .ToList();

                adTypes.Insert(0, new AdTypes
                {
                    AdTypeID = 0,
                    AdTypeName = "Все типы"
                });

                AdTypeComboBox.ItemsSource = adTypes;
                AdTypeComboBox.SelectedIndex = 0;

                // Статусы
                var statuses = _context.AdStatuses
                    .OrderBy(s => s.AdStatusName)
                    .ToList();

                statuses.Insert(0, new AdStatuses
                {
                    AdStatusID = 0,
                    AdStatusName = "Все статусы"
                });

                StatusComboBox.ItemsSource = statuses;

                // Попробуем сразу выбрать "Активно", если есть
                var activeStatus = statuses
                    .FirstOrDefault(s => s.AdStatusName == "Активно");

                if (activeStatus != null)
                {
                    StatusComboBox.SelectedItem = activeStatus;
                }
                else
                {
                    StatusComboBox.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка при загрузке данных для фильтров:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Загрузка объявлений из базы данных
        /// </summary>
        private void LoadAds()
        {
            try
            {
                // Важно: названия навигационных свойств могут отличаться.
                // Если у тебя не City/Category/AdType/AdStatus, поменяй строки Include().
                var adsQuery = _context.Ads
                    .Include("Cities")
                    .Include("Categories")
                    .Include("AdTypes")
                    .Include("AdStatuses");

                var adsFromDb = adsQuery.ToList();

                _allAds = adsFromDb.Select(a => new AdViewModel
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
                    CityName = a.Cities != null ? a.Cities.CityName : string.Empty,
                    CategoryName = a.Categories != null ? a.Categories.CategoryName : string.Empty,
                    AdTypeName = a.AdTypes != null ? a.AdTypes.AdTypeName : string.Empty,
                    StatusName = a.AdStatuses != null ? a.AdStatuses.AdStatusName : string.Empty,
                    ImagePath = GetImageOrPlaceholder(a.ImagePath)
                }).ToList();

                AdsDataGrid.ItemsSource = _allAds;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка при загрузке объявлений:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Возвращает путь к существующей картинке или к заглушке
        /// </summary>
        private string GetImageOrPlaceholder(string imagePathFromDb)
        {
            if (!string.IsNullOrWhiteSpace(imagePathFromDb) &&
                File.Exists(imagePathFromDb))
            {
                return imagePathFromDb;
            }

            if (File.Exists(_placeholderImagePath))
            {
                return _placeholderImagePath;
            }

            // Если даже заглушки нет, вернём пустую строку
            return string.Empty;
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            var loginWindow = new LoginWindow();
            bool? result = loginWindow.ShowDialog();

            if (result == true)
            {
                Users currentUser = loginWindow.AuthenticatedUser;

                MessageBox.Show($"Добро пожаловать, {currentUser.FullName}!",
                    "Успешный вход", MessageBoxButton.OK, MessageBoxImage.Information);

                // Открываем окно "Мои объявления"
                var userAdsWindow = new UserAdsWindow(currentUser);
                userAdsWindow.Show();
            }
        }
    

        /// <summary>
        /// Применение фильтрации и поиска
        /// </summary>
        private void ApplyFilters()
        {
            if (_allAds == null)
            {
                return;
            }

            var filtered = _allAds.AsEnumerable();

            // Фильтр по городу
            var selectedCity = CityComboBox.SelectedValue as int?;
            if (selectedCity.HasValue && selectedCity.Value != 0)
            {
                filtered = filtered.Where(a => a.CityID == selectedCity.Value);
            }

            // Фильтр по категории
            var selectedCategory = CategoryComboBox.SelectedValue as int?;
            if (selectedCategory.HasValue && selectedCategory.Value != 0)
            {
                filtered = filtered.Where(a => a.CategoryID == selectedCategory.Value);
            }

            // Фильтр по типу
            var selectedType = AdTypeComboBox.SelectedValue as int?;
            if (selectedType.HasValue && selectedType.Value != 0)
            {
                filtered = filtered.Where(a => a.AdTypeID == selectedType.Value);
            }

            // Фильтр по статусу
            var selectedStatus = StatusComboBox.SelectedValue as int?;
            if (selectedStatus.HasValue && selectedStatus.Value != 0)
            {
                filtered = filtered.Where(a => a.StatusID == selectedStatus.Value);
            }

            // Поиск по ключевым словам
            var searchText = (SearchTextBox.Text ?? string.Empty).Trim().ToLower();
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                filtered = filtered.Where(a =>
                    (!string.IsNullOrEmpty(a.Title) &&
                     a.Title.ToLower().Contains(searchText))
                    ||
                    (!string.IsNullOrEmpty(a.Description) &&
                     a.Description.ToLower().Contains(searchText)));
            }

            AdsDataGrid.ItemsSource = filtered.ToList();
        }

        private void ApplyFiltersButton_Click(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void ResetFiltersButton_Click(object sender, RoutedEventArgs e)
        {
            SearchTextBox.Text = string.Empty;
            if (CityComboBox.Items.Count > 0) CityComboBox.SelectedIndex = 0;
            if (CategoryComboBox.Items.Count > 0) CategoryComboBox.SelectedIndex = 0;
            if (AdTypeComboBox.Items.Count > 0) AdTypeComboBox.SelectedIndex = 0;
            if (StatusComboBox.Items.Count > 0)
            {
                // Попробуем снова выбрать "Активно"
                var statuses = StatusComboBox.Items.Cast<AdStatuses>().ToList();
                var activeStatus = statuses.FirstOrDefault(s => s.AdStatusName == "Активно");
                if (activeStatus != null)
                {
                    StatusComboBox.SelectedItem = activeStatus;
                }
                else
                {
                    StatusComboBox.SelectedIndex = 0;
                }
            }

            ApplyFilters();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _context.Dispose();
        }
    }

    /// <summary>
    /// Вспомогательный класс для отображения объявлений в таблице
    /// </summary>
    public class AdViewModel
    {
        public int AdID { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime? PublishDate { get; set; }
        public int? Price { get; set; }

        public int CityID { get; set; }
        public int CategoryID { get; set; }
        public int AdTypeID { get; set; }
        public int StatusID { get; set; }

        public string CityName { get; set; }
        public string CategoryName { get; set; }
        public string AdTypeName { get; set; }
        public string StatusName { get; set; }

        public string ImagePath { get; set; }
    }
}
