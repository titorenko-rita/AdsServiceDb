using Microsoft.Win32;
using System;
using System.Linq;
using System.Windows;
using AdsServiceDb;

namespace AdsServiceDb
{
    public partial class EditAdWindow : Window
    {
        private readonly Entities _context = new Entities();
        private readonly Users _currentUser;
        private Ads _ad;              // null = добавление, !null = редактирование
        private readonly int? _adId;  // ID редактируемого объявления

        public EditAdWindow(Users user, int? adId)
        {
            InitializeComponent();
            _currentUser = user;
            _adId = adId;

            LoadCombos();

            if (adId == null)
            {
                HeaderText.Text = "Добавление объявления";
            }
            else
            {
                LoadAd();
                HeaderText.Text = "Редактирование объявления";
            }
        }

        /// <summary>
        /// Загрузка справочников
        /// </summary>
        private void LoadCombos()
        {
            CityCombo.ItemsSource = _context.Cities.ToList();
            CategoryCombo.ItemsSource = _context.Categories.ToList();
            TypeCombo.ItemsSource = _context.AdTypes.ToList();
            StatusCombo.ItemsSource = _context.AdStatuses.ToList();
        }

        /// <summary>
        /// Подгрузка объявления при редактировании
        /// </summary>
        private void LoadAd()
        {
            _ad = _context.Ads.First(a => a.AdID == _adId);

            TitleBox.Text = _ad.Title;
            DescriptionBox.Text = _ad.Description;
            PriceBox.Text = _ad.Price.ToString();
            ImagePathBox.Text = _ad.ImagePath;

            CityCombo.SelectedValue = _ad.CityID;
            CategoryCombo.SelectedValue = _ad.CategoryID;
            TypeCombo.SelectedValue = _ad.AdTypeID;
            StatusCombo.SelectedValue = _ad.StatusID;
        }

        /// <summary>
        /// Кнопка выбора изображения
        /// </summary>
        private void ChooseImage_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog();
            dlg.Filter = "Изображения|*.png;*.jpg;*.jpeg";

            if (dlg.ShowDialog() == true)
            {
                ImagePathBox.Text = dlg.FileName;
            }
        }

        /// <summary>
        /// Сохранение объявления
        /// </summary>
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Проверки
                if (string.IsNullOrWhiteSpace(TitleBox.Text))
                    throw new Exception("Введите заголовок объявления.");

                if (!int.TryParse(PriceBox.Text, out int price) || price < 0)
                    throw new Exception("Цена должна быть целым числом ≥ 0.");

                int selectedStatus = (int)StatusCombo.SelectedValue;

                // Если это новое объявление
                if (_ad == null)
                {
                    _ad = new Ads();
                    _ad.UserID = _currentUser.UserID;
                    _ad.PublishDate = DateTime.Now;
                    _context.Ads.Add(_ad);
                }

                // Общие поля
                _ad.Title = TitleBox.Text;
                _ad.Description = DescriptionBox.Text;
                _ad.Price = price;
                _ad.ImagePath = ImagePathBox.Text;

                _ad.CityID = (int)CityCombo.SelectedValue;
                _ad.CategoryID = (int)CategoryCombo.SelectedValue;
                _ad.AdTypeID = (int)TypeCombo.SelectedValue;

                int oldStatus = _ad.StatusID;
                _ad.StatusID = selectedStatus;

                // --- ЛОГИКА ЗАВЕРШЕНИЯ ОБЪЯВЛЕНИЯ ---
                if (oldStatus != selectedStatus &&
                    StatusCombo.Text == "Завершено")
                {
                    string input = Microsoft.VisualBasic.Interaction.InputBox(
                        "Введите сумму полученной прибыли:",
                        "Завершение объявления",
                        "0");

                    if (!int.TryParse(input, out int profit) || profit < 0)
                        throw new Exception("Сумма прибыли должна быть ≥ 0.");

                    _ad.Price = profit; // По ТЗ сумма хранится в Price

                    // Добавляем прибыль пользователю
                    _currentUser.ProfitAmount += profit;

                    // сохраняем пользователя
                    var userInDb = _context.Users.First(u => u.UserID == _currentUser.UserID);
                    userInDb.ProfitAmount = _currentUser.ProfitAmount;
                }

                _context.SaveChanges();

                MessageBox.Show("Объявление сохранено.",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
