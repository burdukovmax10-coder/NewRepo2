using System;

namespace CreditCardsApp.Models
{
    /// <summary>
    /// Операция по карте (одна строка таблицы dbo.Operations).
    /// </summary>
    public class Operation
    {
        public int Id { get; set; }
        public int CardId { get; set; }
        public string CardDisplay { get; set; }
        public string OpType { get; set; }
        public decimal Amount { get; set; }
        public string Comment { get; set; }
        public DateTime OpDate { get; set; }

        /// <summary>Сумма со знаком: +1 500,00 ₽ или −1 500,00 ₽.</summary>
        public string AmountText
        {
            get
            {
                string sign = OpType == "Пополнение" ? "+" : "−";
                return sign + Amount.ToString("N2") + " ₽";
            }
        }
    }
}
