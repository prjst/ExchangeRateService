using System.Runtime.Serialization;
using System.ServiceModel;

namespace ExchangeRateService
{
    [ServiceContract]
    public interface IExchangeRateService
    {
        [OperationContract]
        double GetExchangeRate(string currencyCode);

        [OperationContract]
        double GetHistoricalExchangeRate(string currencyCode, string date);

        [OperationContract]
        UserAccount CreateUser(string userName);

        [OperationContract]
        UserAccount GetUserByName(string userName);

        [OperationContract]
        string TopUpBalance(int userId, double amountPln);

        [OperationContract]
        BalanceInfo[] GetBalances(int userId);

        [OperationContract]
        TransactionInfo[] GetTransactions(int userId);

        [OperationContract]
        string BuyCurrencyForUser(int userId, string currencyCode, double amount);

        [OperationContract]
        string SellCurrencyForUser(int userId, string currencyCode, double amount);

        [OperationContract]
        string BuyCurrency(string currencyCode, double amount);

        [OperationContract]
        string SellCurrency(string currencyCode, double amount);

        [OperationContract]
        string WithdrawMoney(double amount);

        [OperationContract]
        double GetAccountBalance();
    }

    [DataContract]
    public class UserAccount
    {
        [DataMember]
        public int UserId { get; set; }

        [DataMember]
        public string UserName { get; set; }

        [DataMember]
        public string CreatedAt { get; set; }
    }

    [DataContract]
    public class BalanceInfo
    {
        [DataMember]
        public string CurrencyCode { get; set; }

        [DataMember]
        public double Amount { get; set; }
    }

    [DataContract]
    public class TransactionInfo
    {
        [DataMember]
        public int TransactionId { get; set; }

        [DataMember]
        public string Type { get; set; }

        [DataMember]
        public string CurrencyCode { get; set; }

        [DataMember]
        public double Amount { get; set; }

        [DataMember]
        public double Rate { get; set; }

        [DataMember]
        public double TotalPln { get; set; }

        [DataMember]
        public string CreatedAt { get; set; }
    }
}
