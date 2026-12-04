using System;
using System.Collections.Generic;
using System.Data;
using CreditCardsApp.Models;
using Microsoft.Data.SqlClient;

namespace CreditCardsApp.Data
{
    /// <summary>
    /// Весь доступ к базе данных: подключение и запросы.
    /// </summary>
    public static class Db
    {
        // ============================================================================
        //  СТРОКА ПОДКЛЮЧЕНИЯ — единственное место, которое нужно менять.
        //
        //  Server=...      — имя сервера. Возьмите его из окна входа в SSMS
        //                    (поле «Имя сервера») или выполните в SSMS: SELECT @@SERVERNAME
        //  Database=...    — имя базы, которое создаёт скрипт Database/setup.sql
        //  Trusted_Connection=True — вход по Windows-учётке (как в SSMS через Windows Authentication)
        //
        //  Примеры:
        //    локальный SQL Server Express:  Server=.\SQLEXPRESS
        //    локальный обычный SQL Server:  Server=localhost
        //    удалённый сервер:              Server=192.168.1.10,1433
        //
        //  Если в SSMS вы входите по логину и паролю (SQL Server Authentication),
        //  замените Trusted_Connection на User Id и Password:
        //    Server=192.168.1.10;Database=CreditCardsDb;User Id=sa;Password=ВашПароль;TrustServerCertificate=True;
        // ============================================================================
        public const string ConnectionString =
            @"Server=.\SQLEXPRESS;Database=CreditCardsDb;Trusted_Connection=True;TrustServerCertificate=True;";

        /// <summary>Проверка подключения. Возвращает имя базы данных.</summary>
        public static string GetDatabaseName()
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT DB_NAME()", conn))
                {
                    return Convert.ToString(cmd.ExecuteScalar());
                }
            }
        }

        // ------------------------------------------------------------------------
        //  КАРТЫ
        // ------------------------------------------------------------------------

        /// <summary>Список карт. Если search не пустой — фильтр по номеру, банку или владельцу.</summary>
        public static List<Card> GetCards(string search)
        {
            List<Card> list = new List<Card>();

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                string sql = @"SELECT Id, CardNumber, BankName, HolderName, ExpiryDate, Balance, Status, CreatedAt
                               FROM dbo.Cards";

                if (!string.IsNullOrWhiteSpace(search))
                    sql += " WHERE CardNumber LIKE @q OR BankName LIKE @q OR HolderName LIKE @q";

                sql += " ORDER BY Id DESC";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    if (!string.IsNullOrWhiteSpace(search))
                        cmd.Parameters.AddWithValue("@q", "%" + search.Trim() + "%");

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new Card
                            {
                                Id = reader.GetInt32(0),
                                CardNumber = reader.GetString(1),
                                BankName = reader.GetString(2),
                                HolderName = reader.GetString(3),
                                ExpiryDate = reader.GetString(4),
                                Balance = reader.GetDecimal(5),
                                Status = reader.GetString(6),
                                CreatedAt = reader.GetDateTime(7)
                            });
                        }
                    }
                }
            }

            return list;
        }

        public static void InsertCard(Card card)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                string sql = @"INSERT INTO dbo.Cards (CardNumber, BankName, HolderName, ExpiryDate, Balance, Status)
                               VALUES (@number, @bank, @holder, @expiry, @balance, @status)";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    AddCardParameters(cmd, card);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void UpdateCard(Card card)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                string sql = @"UPDATE dbo.Cards
                               SET CardNumber = @number,
                                   BankName   = @bank,
                                   HolderName = @holder,
                                   ExpiryDate = @expiry,
                                   Balance    = @balance,
                                   Status     = @status
                               WHERE Id = @id";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    AddCardParameters(cmd, card);
                    cmd.Parameters.AddWithValue("@id", card.Id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void DeleteCard(int id)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Cards WHERE Id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static void AddCardParameters(SqlCommand cmd, Card card)
        {
            cmd.Parameters.AddWithValue("@number", card.CardNumber);
            cmd.Parameters.AddWithValue("@bank", card.BankName);
            cmd.Parameters.AddWithValue("@holder", card.HolderName);
            cmd.Parameters.AddWithValue("@expiry", card.ExpiryDate);
            cmd.Parameters.AddWithValue("@balance", card.Balance);
            cmd.Parameters.AddWithValue("@status", card.Status);
        }

        // ------------------------------------------------------------------------
        //  ОПЕРАЦИИ
        // ------------------------------------------------------------------------

        /// <summary>История операций по всем картам (свежие сверху).</summary>
        public static List<Operation> GetOperations()
        {
            List<Operation> list = new List<Operation>();

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                string sql = @"SELECT o.Id, o.CardId, c.CardNumber, c.BankName,
                                      o.OpType, o.Amount, o.Comment, o.OpDate
                               FROM dbo.Operations o
                               INNER JOIN dbo.Cards c ON c.Id = o.CardId
                               ORDER BY o.OpDate DESC, o.Id DESC";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new Operation
                        {
                            Id = reader.GetInt32(0),
                            CardId = reader.GetInt32(1),
                            CardDisplay = Card.Mask(reader.GetString(2)) + " · " + reader.GetString(3),
                            OpType = reader.GetString(4),
                            Amount = reader.GetDecimal(5),
                            Comment = reader.IsDBNull(6) ? "" : reader.GetString(6),
                            OpDate = reader.GetDateTime(7)
                        });
                    }
                }
            }

            return list;
        }

        /// <summary>
        /// Проводит операцию: меняет баланс карты и пишет строку в историю.
        /// Всё выполняется в одной транзакции — либо оба действия, либо ни одного.
        /// </summary>
        public static void AddOperation(int cardId, string opType, decimal amount, string comment)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                using (SqlTransaction tx = conn.BeginTransaction())
                {
                    decimal balance;
                    string status;

                    // 1. Читаем текущий баланс и статус карты (UPDLOCK — чтобы не было гонок).
                    using (SqlCommand cmd = new SqlCommand(
                        "SELECT Balance, Status FROM dbo.Cards WITH (UPDLOCK, ROWLOCK) WHERE Id = @id", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", cardId);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                                throw new InvalidOperationException("Карта не найдена.");

                            balance = reader.GetDecimal(0);
                            status = reader.GetString(1);
                        }
                    }

                    if (status != "Активна")
                        throw new InvalidOperationException("Операция невозможна: статус карты — «" + status + "».");

                    // 2. Считаем новый баланс.
                    decimal delta = opType == "Пополнение" ? amount : -amount;

                    if (balance + delta < 0)
                        throw new InvalidOperationException(
                            "Недостаточно средств. Доступно: " + balance.ToString("N2") + " ₽.");

                    // 3. Обновляем баланс карты.
                    using (SqlCommand cmd = new SqlCommand(
                        "UPDATE dbo.Cards SET Balance = Balance + @delta WHERE Id = @id", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@delta", delta);
                        cmd.Parameters.AddWithValue("@id", cardId);
                        cmd.ExecuteNonQuery();
                    }

                    // 4. Записываем операцию в историю.
                    using (SqlCommand cmd = new SqlCommand(
                        @"INSERT INTO dbo.Operations (CardId, OpType, Amount, Comment)
                          VALUES (@cardId, @type, @amount, @comment)", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@cardId", cardId);
                        cmd.Parameters.AddWithValue("@type", opType);
                        cmd.Parameters.AddWithValue("@amount", amount);
                        cmd.Parameters.AddWithValue("@comment",
                            string.IsNullOrWhiteSpace(comment) ? (object)DBNull.Value : comment.Trim());
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                }
            }
        }
    }
}
