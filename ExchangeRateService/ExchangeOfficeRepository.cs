using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;

namespace ExchangeRateService
{
    internal class ExchangeOfficeRepository
    {
        private readonly object syncRoot = new object();
        private readonly string databasePath;
        private readonly DataSet database;

        public ExchangeOfficeRepository()
        {
            string assemblyDirectory = Path.GetDirectoryName(typeof(ExchangeOfficeRepository).Assembly.Location);
            string dataDirectory = Path.Combine(assemblyDirectory, "App_Data");
            Directory.CreateDirectory(dataDirectory);

            databasePath = Path.Combine(dataDirectory, "ExchangeOfficeDatabase.xml");
            database = CreateDatabaseSchema();
            LoadDatabase();
        }

        public UserAccount CreateUser(string userName)
        {
            lock (syncRoot)
            {
                DataRow existingUser = FindUserByName(userName);
                if (existingUser != null)
                    return ReadUser(existingUser);

                DataTable users = database.Tables["Users"];
                DataRow user = users.NewRow();
                user["UserId"] = GetNextId(users, "UserId");
                user["UserName"] = userName;
                user["CreatedAt"] = DateTime.UtcNow;
                users.Rows.Add(user);
                SaveDatabase();

                return ReadUser(user);
            }
        }

        public UserAccount GetUserByName(string userName)
        {
            lock (syncRoot)
            {
                DataRow user = FindUserByName(userName);
                return user == null ? null : ReadUser(user);
            }
        }

        public BalanceInfo[] GetBalances(int userId)
        {
            lock (syncRoot)
            {
                EnsureUserExists(userId);

                return database.Tables["Balances"]
                    .AsEnumerable()
                    .Where(row => row.Field<int>("UserId") == userId)
                    .OrderBy(row => row.Field<string>("CurrencyCode") == "PLN" ? 0 : 1)
                    .ThenBy(row => row.Field<string>("CurrencyCode"))
                    .Select(row => new BalanceInfo
                    {
                        CurrencyCode = row.Field<string>("CurrencyCode"),
                        Amount = Convert.ToDouble(row.Field<decimal>("Amount"), CultureInfo.InvariantCulture)
                    })
                    .ToArray();
            }
        }

        public TransactionInfo[] GetTransactions(int userId)
        {
            lock (syncRoot)
            {
                EnsureUserExists(userId);

                return database.Tables["Transactions"]
                    .AsEnumerable()
                    .Where(row => row.Field<int>("UserId") == userId)
                    .OrderByDescending(row => row.Field<int>("TransactionId"))
                    .Select(row => new TransactionInfo
                    {
                        TransactionId = row.Field<int>("TransactionId"),
                        Type = row.Field<string>("Type"),
                        CurrencyCode = row.Field<string>("CurrencyCode"),
                        Amount = Convert.ToDouble(row.Field<decimal>("Amount"), CultureInfo.InvariantCulture),
                        Rate = Convert.ToDouble(row.Field<decimal>("Rate"), CultureInfo.InvariantCulture),
                        TotalPln = Convert.ToDouble(row.Field<decimal>("TotalPln"), CultureInfo.InvariantCulture),
                        CreatedAt = row.Field<DateTime>("CreatedAt").ToString("yyyy-MM-dd HH:mm:ss")
                    })
                    .ToArray();
            }
        }

        public string TopUpBalance(int userId, decimal amountPln)
        {
            lock (syncRoot)
            {
                EnsureUserExists(userId);
                ChangeBalance(userId, "PLN", amountPln);
                AddTransaction(userId, "TOP_UP", "PLN", amountPln, 1m, amountPln);
                SaveDatabase();

                decimal newBalance = GetBalance(userId, "PLN");
                return $"Top-up successful. New PLN balance: {newBalance:0.00} PLN.";
            }
        }

        public string BuyCurrency(int userId, string currencyCode, decimal amount, decimal rate)
        {
            lock (syncRoot)
            {
                EnsureUserExists(userId);
                decimal costPln = Math.Round(amount * rate, 4);
                decimal plnBalance = GetBalance(userId, "PLN");

                if (plnBalance < costPln)
                    return $"Not enough PLN. Required: {costPln:0.00} PLN, available: {plnBalance:0.00} PLN.";

                ChangeBalance(userId, "PLN", -costPln);
                ChangeBalance(userId, currencyCode, amount);
                AddTransaction(userId, "BUY", currencyCode, amount, rate, costPln);
                SaveDatabase();

                return $"Bought {amount:0.####} {currencyCode} for {costPln:0.00} PLN at rate {rate:0.0000}.";
            }
        }

        public string SellCurrency(int userId, string currencyCode, decimal amount, decimal rate)
        {
            lock (syncRoot)
            {
                EnsureUserExists(userId);
                decimal currencyBalance = GetBalance(userId, currencyCode);

                if (currencyBalance < amount)
                    return $"Not enough {currencyCode}. Available: {currencyBalance:0.####} {currencyCode}.";

                decimal totalPln = Math.Round(amount * rate, 4);
                ChangeBalance(userId, currencyCode, -amount);
                ChangeBalance(userId, "PLN", totalPln);
                AddTransaction(userId, "SELL", currencyCode, amount, rate, totalPln);
                SaveDatabase();

                return $"Sold {amount:0.####} {currencyCode} for {totalPln:0.00} PLN at rate {rate:0.0000}.";
            }
        }

        private DataSet CreateDatabaseSchema()
        {
            DataSet dataSet = new DataSet("ExchangeOfficeDatabase");

            DataTable users = new DataTable("Users");
            users.Columns.Add("UserId", typeof(int));
            users.Columns.Add("UserName", typeof(string));
            users.Columns.Add("CreatedAt", typeof(DateTime));
            users.PrimaryKey = new[] { users.Columns["UserId"] };
            dataSet.Tables.Add(users);

            DataTable balances = new DataTable("Balances");
            balances.Columns.Add("UserId", typeof(int));
            balances.Columns.Add("CurrencyCode", typeof(string));
            balances.Columns.Add("Amount", typeof(decimal));
            balances.PrimaryKey = new[] { balances.Columns["UserId"], balances.Columns["CurrencyCode"] };
            dataSet.Tables.Add(balances);

            DataTable transactions = new DataTable("Transactions");
            transactions.Columns.Add("TransactionId", typeof(int));
            transactions.Columns.Add("UserId", typeof(int));
            transactions.Columns.Add("Type", typeof(string));
            transactions.Columns.Add("CurrencyCode", typeof(string));
            transactions.Columns.Add("Amount", typeof(decimal));
            transactions.Columns.Add("Rate", typeof(decimal));
            transactions.Columns.Add("TotalPln", typeof(decimal));
            transactions.Columns.Add("CreatedAt", typeof(DateTime));
            transactions.PrimaryKey = new[] { transactions.Columns["TransactionId"] };
            dataSet.Tables.Add(transactions);

            return dataSet;
        }

        private void LoadDatabase()
        {
            if (File.Exists(databasePath))
                database.ReadXml(databasePath, XmlReadMode.ReadSchema);
        }

        private void SaveDatabase()
        {
            database.WriteXml(databasePath, XmlWriteMode.WriteSchema);
        }

        private DataRow FindUserByName(string userName)
        {
            return database.Tables["Users"]
                .AsEnumerable()
                .FirstOrDefault(row => string.Equals(row.Field<string>("UserName"), userName, StringComparison.OrdinalIgnoreCase));
        }

        private void EnsureUserExists(int userId)
        {
            if (database.Tables["Users"].Rows.Find(userId) == null)
                throw new InvalidOperationException("User account was not found.");
        }

        private decimal GetBalance(int userId, string currencyCode)
        {
            DataRow balance = database.Tables["Balances"].Rows.Find(new object[] { userId, currencyCode });
            return balance == null ? 0m : balance.Field<decimal>("Amount");
        }

        private void ChangeBalance(int userId, string currencyCode, decimal change)
        {
            DataTable balances = database.Tables["Balances"];
            DataRow balance = balances.Rows.Find(new object[] { userId, currencyCode });

            if (balance == null)
            {
                balance = balances.NewRow();
                balance["UserId"] = userId;
                balance["CurrencyCode"] = currencyCode;
                balance["Amount"] = 0m;
                balances.Rows.Add(balance);
            }

            balance["Amount"] = balance.Field<decimal>("Amount") + change;
        }

        private void AddTransaction(int userId, string type, string currencyCode, decimal amount, decimal rate, decimal totalPln)
        {
            DataTable transactions = database.Tables["Transactions"];
            DataRow transaction = transactions.NewRow();
            transaction["TransactionId"] = GetNextId(transactions, "TransactionId");
            transaction["UserId"] = userId;
            transaction["Type"] = type;
            transaction["CurrencyCode"] = currencyCode;
            transaction["Amount"] = amount;
            transaction["Rate"] = rate;
            transaction["TotalPln"] = totalPln;
            transaction["CreatedAt"] = DateTime.UtcNow;
            transactions.Rows.Add(transaction);
        }

        private static int GetNextId(DataTable table, string columnName)
        {
            if (table.Rows.Count == 0)
                return 1;

            return table.AsEnumerable().Max(row => row.Field<int>(columnName)) + 1;
        }

        private static UserAccount ReadUser(DataRow row)
        {
            return new UserAccount
            {
                UserId = row.Field<int>("UserId"),
                UserName = row.Field<string>("UserName"),
                CreatedAt = row.Field<DateTime>("CreatedAt").ToString("yyyy-MM-dd HH:mm:ss")
            };
        }
    }
}
