using System;
using System.Globalization;
using System.ServiceModel;
using ExchangeRateService;

namespace ExchangeRateClient
{
    class Program
    {
        static void Main(string[] args)
        {
            BasicHttpBinding binding = new BasicHttpBinding();
            EndpointAddress address = new EndpointAddress("http://localhost:8733/ExchangeRateService");
            ChannelFactory<IExchangeRateService> factory = new ChannelFactory<IExchangeRateService>(binding, address);
            IExchangeRateService client = factory.CreateChannel();

            UserAccount currentUser = null;

            try
            {
                while (true)
                {
                    Console.Clear();
                    Console.WriteLine("=== Currency Exchange Office ===");
                    Console.WriteLine(currentUser == null
                        ? "Current account: none"
                        : $"Current account: {currentUser.UserName} (ID: {currentUser.UserId})");
                    Console.WriteLine();
                    Console.WriteLine("1. Create or select user account");
                    Console.WriteLine("2. Top up PLN balance");
                    Console.WriteLine("3. View balances");
                    Console.WriteLine("4. Get current exchange rate");
                    Console.WriteLine("5. Get historical exchange rate");
                    Console.WriteLine("6. Buy currency");
                    Console.WriteLine("7. Sell currency");
                    Console.WriteLine("8. View transaction history");
                    Console.WriteLine("0. Exit");
                    Console.Write("Choose an option: ");
                    string option = Console.ReadLine();

                    try
                    {
                        switch (option)
                        {
                            case "1":
                                currentUser = CreateOrSelectUser(client);
                                break;
                            case "2":
                                RequireUser(currentUser);
                                Console.Write("Amount to top up (PLN): ");
                                double topUpAmount = ReadDouble();
                                Console.WriteLine(client.TopUpBalance(currentUser.UserId, topUpAmount));
                                break;
                            case "3":
                                RequireUser(currentUser);
                                PrintBalances(client.GetBalances(currentUser.UserId));
                                break;
                            case "4":
                                Console.Write("Currency code: ");
                                string currentCode = Console.ReadLine();
                                Console.WriteLine($"Current rate: {client.GetExchangeRate(currentCode):0.0000} PLN");
                                break;
                            case "5":
                                Console.Write("Currency code: ");
                                string historicalCode = Console.ReadLine();
                                Console.Write("Date (yyyy-MM-dd): ");
                                string date = Console.ReadLine();
                                Console.WriteLine($"Historical rate: {client.GetHistoricalExchangeRate(historicalCode, date):0.0000} PLN");
                                break;
                            case "6":
                                RequireUser(currentUser);
                                Console.Write("Currency code to buy: ");
                                string buyCode = Console.ReadLine();
                                Console.Write("Amount: ");
                                double buyAmount = ReadDouble();
                                Console.WriteLine(client.BuyCurrencyForUser(currentUser.UserId, buyCode, buyAmount));
                                break;
                            case "7":
                                RequireUser(currentUser);
                                Console.Write("Currency code to sell: ");
                                string sellCode = Console.ReadLine();
                                Console.Write("Amount: ");
                                double sellAmount = ReadDouble();
                                Console.WriteLine(client.SellCurrencyForUser(currentUser.UserId, sellCode, sellAmount));
                                break;
                            case "8":
                                RequireUser(currentUser);
                                PrintTransactions(client.GetTransactions(currentUser.UserId));
                                break;
                            case "0":
                                ((IClientChannel)client).Close();
                                factory.Close();
                                return;
                            default:
                                Console.WriteLine("Invalid choice.");
                                break;
                        }
                    }
                    catch (FaultException ex)
                    {
                        Console.WriteLine("Error: " + ex.Message);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Error: " + ex.Message);
                    }

                    Console.WriteLine("Press ENTER to continue...");
                    Console.ReadLine();
                }
            }
            finally
            {
                CloseClient(client, factory);
            }
        }

        private static UserAccount CreateOrSelectUser(IExchangeRateService client)
        {
            Console.Write("User name: ");
            string userName = Console.ReadLine();
            UserAccount user = client.CreateUser(userName);
            Console.WriteLine($"Account ready: {user.UserName} (ID: {user.UserId})");
            return user;
        }

        private static void PrintBalances(BalanceInfo[] balances)
        {
            if (balances.Length == 0)
            {
                Console.WriteLine("No balances yet. Top up PLN first.");
                return;
            }

            Console.WriteLine("Balances:");
            foreach (BalanceInfo balance in balances)
                Console.WriteLine($"{balance.CurrencyCode}: {balance.Amount:0.####}");
        }

        private static void PrintTransactions(TransactionInfo[] transactions)
        {
            if (transactions.Length == 0)
            {
                Console.WriteLine("No transactions yet.");
                return;
            }

            Console.WriteLine("Recent transactions:");
            foreach (TransactionInfo transaction in transactions)
            {
                Console.WriteLine(
                    $"#{transaction.TransactionId} {transaction.CreatedAt} {transaction.Type} " +
                    $"{transaction.Amount:0.####} {transaction.CurrencyCode}, rate {transaction.Rate:0.0000}, total {transaction.TotalPln:0.00} PLN");
            }
        }

        private static void RequireUser(UserAccount user)
        {
            if (user == null)
                throw new InvalidOperationException("Create or select a user account first.");
        }

        private static double ReadDouble()
        {
            string text = Console.ReadLine();

            if (!double.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out double value) &&
                !double.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out value))
            {
                throw new InvalidOperationException("Enter a valid number.");
            }

            return value;
        }

        private static void CloseClient(IExchangeRateService client, ChannelFactory<IExchangeRateService> factory)
        {
            try
            {
                IClientChannel channel = client as IClientChannel;
                if (channel != null && channel.State != CommunicationState.Closed)
                    channel.Close();

                if (factory != null && factory.State != CommunicationState.Closed)
                    factory.Close();
            }
            catch
            {
                IClientChannel channel = client as IClientChannel;
                if (channel != null)
                    channel.Abort();

                if (factory != null)
                    factory.Abort();
            }
        }
    }
}
