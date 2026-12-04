using System;
using System.Linq;

namespace CreditCardsApp.Models
{
    /// <summary>
    /// Кредитная карта (одна строка таблицы dbo.Cards).
    /// </summary>
    public class Card
    {
        public int Id { get; set; }
        public string CardNumber { get; set; }
        public string BankName { get; set; }
        public string HolderName { get; set; }
        public string ExpiryDate { get; set; }
        public decimal Balance { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }

        /// <summary>Номер в виде **** **** **** 1234 — для таблицы.</summary>
        public string MaskedNumber
        {
            get { return Mask(CardNumber); }
        }

        /// <summary>Подпись для выпадающего списка карт.</summary>
        public string DisplayName
        {
            get { return Mask(CardNumber) + " · " + BankName; }
        }

        public static string Mask(string number)
        {
            if (string.IsNullOrWhiteSpace(number))
                return "";

            string digits = new string(number.Where(char.IsDigit).ToArray());
            if (digits.Length < 4)
                return number;

            return "**** **** **** " + digits.Substring(digits.Length - 4);
        }
    }
}
