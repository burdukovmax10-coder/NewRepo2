using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CreditCardsApp.Data;
using CreditCardsApp.Models;
using Microsoft.Data.SqlClient;

namespace CreditCardsApp
{
    public partial class MainWindow : Window
    {
        // Id карты, которая сейчас редактируется (null — режим добавления).
        private int? _editingId;

        // Удалось ли подключиться к базе при запуске.
        private bool _connected;

        public MainWindow()
        {
            InitializeComponent();

            StatusCombo.ItemsSource = new[] { "Активна", "Заблокирована", "Просрочена" };
            StatusCombo.SelectedIndex = 0;

            OpTypeCombo.ItemsSource = new[] { "Пополнение", "Списание" };
            OpTypeCombo.SelectedIndex = 0;

            Loaded += MainWindow_Loaded;
        }

        // ====================================================================
        //  ЗАПУСК И ПОДКЛЮЧЕНИЕ К БАЗЕ
        // ====================================================================
        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                string dbName = Db.GetDatabaseName();

                _connected = true;
                ConnectionStatus.Text = "База данных: " + dbName;
                StatusDot.Fill = (Brush)FindResource("SuccessBrush");

                LoadCards();
                LoadCardSelector();
                LoadOperations();
            }
            catch (Exception ex)
            {
                _connected = false;
                ConnectionStatus.Text = "Нет подключения к базе";
                StatusDot.Fill = (Brush)FindResource("DangerBrush");

                MessageBox.Show(this,
                    "Не удалось подключиться к SQL Server.\n\n" + ex.Message +
                    "\n\nПроверьте:\n" +
                    "1) SQL Server запущен и доступен;\n" +
                    "2) скрипт Database/setup.sql выполнен в SSMS;\n" +
                    "3) строка подключения в файле Data/Db.cs совпадает с вашим сервером.",
                    "Ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ====================================================================
        //  ЗАГРУЗКА ДАННЫХ
        // ====================================================================
        private void LoadCards()
        {
            List<Card> cards = Db.GetCards(SearchBox.Text.Trim());
            CardsGrid.ItemsSource = cards;
            CardsCountText.Text = "Всего карт: " + cards.Count;
        }

        private void LoadCardSelector(int? selectedId = null)
        {
            List<Card> cards = Db.GetCards("");

            CardSelector.ItemsSource = cards;

            if (selectedId.HasValue)
                CardSelector.SelectedValue = selectedId.Value;
            else if (cards.Count > 0)
                CardSelector.SelectedIndex = 0;
        }

        private void LoadOperations()
        {
            List<Operation> operations = Db.GetOperations();
            OperationsGrid.ItemsSource = operations;
            OperationsCountText.Text = "Операций: " + operations.Count;
        }

        // ====================================================================
        //  КАРТЫ: ДОБАВЛЕНИЕ / ИЗМЕНЕНИЕ / УДАЛЕНИЕ
        // ====================================================================
        private void SaveCard_Click(object sender, RoutedEventArgs e)
        {
            string number = DigitsOnly(NumberBox.Text);
            string bank = BankBox.Text.Trim();
            string holder = HolderBox.Text.Trim();
            string expiry = ExpiryBox.Text.Trim();
            string status = StatusCombo.SelectedItem as string ?? "Активна";

            if (number.Length != 16)
            {
                ShowWarning("Номер карты должен содержать ровно 16 цифр.");
                NumberBox.Focus();
                return;
            }

            if (bank.Length == 0)
            {
                ShowWarning("Укажите банк.");
                BankBox.Focus();
                return;
            }

            if (holder.Length == 0)
            {
                ShowWarning("Укажите владельца карты.");
                HolderBox.Focus();
                return;
            }

            if (!Regex.IsMatch(expiry, @"^(0[1-9]|1[0-2])/\d{2}$"))
            {
                ShowWarning("Срок действия укажите в формате ММ/ГГ, например 12/27.");
                ExpiryBox.Focus();
                return;
            }

            decimal balance;
            if (!TryParseMoney(BalanceBox.Text, out balance) || balance < 0)
            {
                ShowWarning("Баланс должен быть неотрицательным числом, например 15000 или 15000,50.");
                BalanceBox.Focus();
                return;
            }

            Card card = new Card
            {
                CardNumber = number,
                BankName = bank,
                HolderName = holder,
                ExpiryDate = expiry,
                Balance = balance,
                Status = status
            };

            try
            {
                if (_editingId.HasValue)
                {
                    card.Id = _editingId.Value;
                    Db.UpdateCard(card);
                }
                else
                {
                    Db.InsertCard(card);
                }

                int? selectedId = _editingId;

                LoadCards();
                LoadCardSelector(selectedId);
                LoadOperations();
                ClearForm();

                MessageBox.Show(this, "Данные карты сохранены.", "Готово",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                ShowWarning("Карта с таким номером уже есть в базе.");
            }
            catch (Exception ex)
            {
                ShowError("Не удалось сохранить карту.\n\n" + ex.Message);
            }
        }

        private void DeleteCard_Click(object sender, RoutedEventArgs e)
        {
            if (!_editingId.HasValue)
            {
                ShowWarning("Сначала выберите карту в таблице.");
                return;
            }

            MessageBoxResult answer = MessageBox.Show(this,
                "Удалить карту? Вместе с ней удалится история операций по этой карте.",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
                return;

            try
            {
                Db.DeleteCard(_editingId.Value);

                LoadCards();
                LoadCardSelector();
                LoadOperations();
                ClearForm();
            }
            catch (Exception ex)
            {
                ShowError("Не удалось удалить карту.\n\n" + ex.Message);
            }
        }

        private void CardsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            Card card = CardsGrid.SelectedItem as Card;
            if (card != null)
                FillForm(card);
        }

        private void FillForm(Card card)
        {
            _editingId = card.Id;

            FormTitle.Text = "Редактирование карты";
            NumberBox.Text = FormatCardNumber(card.CardNumber);
            BankBox.Text = card.BankName;
            HolderBox.Text = card.HolderName;
            ExpiryBox.Text = card.ExpiryDate;
            BalanceBox.Text = card.Balance.ToString("0.00");
            StatusCombo.SelectedItem = card.Status;
            if (StatusCombo.SelectedIndex < 0)
                StatusCombo.SelectedIndex = 0;

            SaveButton.Content = "Сохранить изменения";
            DeleteButton.IsEnabled = true;
        }

        private void ClearForm_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        private void ClearForm()
        {
            _editingId = null;

            FormTitle.Text = "Новая карта";
            NumberBox.Text = "";
            BankBox.Text = "";
            HolderBox.Text = "";
            ExpiryBox.Text = "";
            BalanceBox.Text = "0";
            StatusCombo.SelectedIndex = 0;

            SaveButton.Content = "Добавить карту";
            DeleteButton.IsEnabled = false;
            CardsGrid.SelectedItem = null;
        }

        // ====================================================================
        //  ОПЕРАЦИИ
        // ====================================================================
        private void AddOperation_Click(object sender, RoutedEventArgs e)
        {
            if (CardSelector.SelectedValue == null)
            {
                ShowWarning("Выберите карту.");
                return;
            }

            int cardId = Convert.ToInt32(CardSelector.SelectedValue);
            string opType = OpTypeCombo.SelectedItem as string;

            if (string.IsNullOrEmpty(opType))
            {
                ShowWarning("Выберите тип операции.");
                return;
            }

            decimal amount;
            if (!TryParseMoney(AmountBox.Text, out amount) || amount <= 0)
            {
                ShowWarning("Введите сумму больше нуля, например 1500 или 1500,50.");
                AmountBox.Focus();
                return;
            }

            try
            {
                Db.AddOperation(cardId, opType, amount, CommentBox.Text);

                AmountBox.Text = "";
                CommentBox.Text = "";

                LoadCards();
                LoadCardSelector(cardId);
                LoadOperations();

                MessageBox.Show(this, "Операция проведена, баланс карты обновлён.", "Готово",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (InvalidOperationException ex)
            {
                ShowWarning(ex.Message);
            }
            catch (Exception ex)
            {
                ShowError("Не удалось провести операцию.\n\n" + ex.Message);
            }
        }

        // ====================================================================
        //  ПРОЧЕЕ
        // ====================================================================
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_connected || !IsLoaded)
                return;

            try
            {
                LoadCards();
            }
            catch
            {
                // Во время набора не показываем сообщения, чтобы не мешать.
            }
        }

        private void RefreshCards_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int? selectedId = null;
                if (CardSelector.SelectedValue != null)
                    selectedId = Convert.ToInt32(CardSelector.SelectedValue);

                LoadCards();
                LoadCardSelector(selectedId);
                LoadOperations();
            }
            catch (Exception ex)
            {
                ShowError("Не удалось обновить данные.\n\n" + ex.Message);
            }
        }

        private static string DigitsOnly(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";

            List<char> chars = new List<char>();
            foreach (char c in text)
            {
                if (char.IsDigit(c))
                    chars.Add(c);
            }

            return new string(chars.ToArray());
        }

        private static string FormatCardNumber(string number)
        {
            if (string.IsNullOrEmpty(number))
                return "";

            List<string> parts = new List<string>();
            for (int i = 0; i < number.Length; i += 4)
                parts.Add(number.Substring(i, Math.Min(4, number.Length - i)));

            return string.Join(" ", parts);
        }

        private static bool TryParseMoney(string text, out decimal value)
        {
            value = 0m;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            string normalized = text
                .Replace(" ", "")
                .Replace("\u00A0", "")
                .Replace("₽", "")
                .Replace(',', '.');

            return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }

        private void ShowWarning(string text)
        {
            MessageBox.Show(this, text, "Проверка данных",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void ShowError(string text)
        {
            MessageBox.Show(this, text, "Ошибка",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
