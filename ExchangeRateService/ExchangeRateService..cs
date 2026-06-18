using System;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.ServiceModel;
using System.Text.RegularExpressions;

namespace ExchangeRateService
{
    public class ExchangeRateService : IExchangeRateService
    {
        private static double accountBalancePLN = 10000.00;
        private static readonly HttpClient httpClient = new HttpClient(new HttpClientHandler { UseProxy = false });
        private static readonly ExchangeOfficeRepository repository = new ExchangeOfficeRepository();
        private const string NbpCurrentRateUrl = "https://api.nbp.pl/api/exchangerates/rates/a/{0}/?format=json";
        private const string NbpHistoricalRateUrl = "https://api.nbp.pl/api/exchangerates/rates/a/{0}/{1}/?format=json";

        public double GetExchangeRate(string currencyCode)
        {
            return GetRateFromNbp(currencyCode, null);
        }

        public double GetHistoricalExchangeRate(string currencyCode, string date)
        {
            if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate))
                throw new FaultException("Date must use yyyy-MM-dd format, for example 2026-06-16.");

            if (parsedDate.Date > DateTime.Today)
                throw new FaultException("Historical exchange rate date cannot be in the future.");

            return GetRateFromNbp(currencyCode, parsedDate.ToString("yyyy-MM-dd"));
        }

        public UserAccount CreateUser(string userName)
        {
            string normalizedUserName = NormalizeUserName(userName);
            return repository.CreateUser(normalizedUserName);
        }

        public UserAccount GetUserByName(string userName)
        {
            string normalizedUserName = NormalizeUserName(userName);
            return repository.GetUserByName(normalizedUserName);
        }

        public string TopUpBalance(int userId, double amountPln)
        {
            decimal amount = ToPositiveDecimal(amountPln, "Top-up amount");
            return repository.TopUpBalance(userId, amount);
        }

        public BalanceInfo[] GetBalances(int userId)
        {
            return repository.GetBalances(userId);
        }

        public TransactionInfo[] GetTransactions(int userId)
        {
            return repository.GetTransactions(userId);
        }

        public string BuyCurrencyForUser(int userId, string currencyCode, double amount)
        {
            string normalizedCode = NormalizeCurrencyCode(currencyCode);
            decimal exchangeAmount = ToPositiveDecimal(amount, "Currency amount");
            decimal rate = Convert.ToDecimal(GetExchangeRate(normalizedCode), CultureInfo.InvariantCulture);
            return repository.BuyCurrency(userId, normalizedCode, exchangeAmount, rate);
        }

        public string SellCurrencyForUser(int userId, string currencyCode, double amount)
        {
            string normalizedCode = NormalizeCurrencyCode(currencyCode);
            decimal exchangeAmount = ToPositiveDecimal(amount, "Currency amount");
            decimal rate = Convert.ToDecimal(GetExchangeRate(normalizedCode), CultureInfo.InvariantCulture);
            return repository.SellCurrency(userId, normalizedCode, exchangeAmount, rate);
        }

        public string BuyCurrency(string currencyCode, double amount)
        {
            double rate = GetExchangeRate(currencyCode);
            double cost = rate * amount;

            if (accountBalancePLN < cost)
                return $"Not enough funds. You need {cost:0.00} PLN.";

            accountBalancePLN -= cost;
            return $"Bought {amount:0.####} {NormalizeCurrencyCode(currencyCode)} for {cost:0.00} PLN. New balance: {accountBalancePLN:0.00} PLN.";
        }

        public string SellCurrency(string currencyCode, double amount)
        {
            double rate = GetExchangeRate(currencyCode);
            double earnings = rate * amount;
            accountBalancePLN += earnings;

            return $"Sold {amount:0.####} {NormalizeCurrencyCode(currencyCode)} for {earnings:0.00} PLN. New balance: {accountBalancePLN:0.00} PLN.";
        }

        public string WithdrawMoney(double amount)
        {
            if (accountBalancePLN < amount)
                return $"Not enough balance. You have {accountBalancePLN:0.00} PLN.";

            accountBalancePLN -= amount;
            return $"Withdrew {amount:0.00} PLN. Remaining balance: {accountBalancePLN:0.00} PLN.";
        }

        public double GetAccountBalance()
        {
            return accountBalancePLN;
        }

        private static double GetRateFromNbp(string currencyCode, string historicalDate)
        {
            string normalizedCode = NormalizeCurrencyCode(currencyCode);

            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            string url = string.IsNullOrWhiteSpace(historicalDate)
                ? string.Format(NbpCurrentRateUrl, normalizedCode.ToLowerInvariant())
                : string.Format(NbpHistoricalRateUrl, normalizedCode.ToLowerInvariant(), historicalDate);

            try
            {
                HttpResponseMessage response = httpClient.GetAsync(url).Result;

                if (response.StatusCode == HttpStatusCode.NotFound)
                    throw new FaultException($"No NBP exchange rate was found for {normalizedCode}.");

                if (!response.IsSuccessStatusCode)
                    throw new FaultException($"NBP API returned an error: {(int)response.StatusCode} {response.ReasonPhrase}.");

                using (var stream = response.Content.ReadAsStreamAsync().Result)
                {
                    var serializer = new DataContractJsonSerializer(typeof(NbpExchangeRateResponse));
                    var nbpResponse = (NbpExchangeRateResponse)serializer.ReadObject(stream);

                    if (nbpResponse == null || nbpResponse.Rates == null || nbpResponse.Rates.Length == 0)
                        throw new FaultException($"NBP API did not return a rate for {normalizedCode}.");

                    return nbpResponse.Rates[0].Mid;
                }
            }
            catch (FaultException)
            {
                throw;
            }
            catch (AggregateException ex)
            {
                Exception innerException = ex.GetBaseException();
                throw new FaultException("Could not retrieve the exchange rate from the NBP API: " + innerException.Message);
            }
            catch (Exception ex)
            {
                throw new FaultException("Could not retrieve the exchange rate from the NBP API: " + ex.Message);
            }
        }

        private static string NormalizeCurrencyCode(string currencyCode)
        {
            if (string.IsNullOrWhiteSpace(currencyCode))
                throw new FaultException("Currency code is required.");

            string normalizedCode = currencyCode.Trim().ToUpperInvariant();

            if (normalizedCode == "PLN")
                throw new FaultException("PLN is the base currency. Use another code such as USD, EUR or GBP.");

            if (!Regex.IsMatch(normalizedCode, "^[A-Z]{3}$"))
                throw new FaultException("Currency code must contain exactly 3 letters, for example USD, EUR or GBP.");

            return normalizedCode;
        }

        private static string NormalizeUserName(string userName)
        {
            if (string.IsNullOrWhiteSpace(userName))
                throw new FaultException("User name is required.");

            string normalizedUserName = userName.Trim();

            if (normalizedUserName.Length > 50)
                throw new FaultException("User name cannot be longer than 50 characters.");

            return normalizedUserName;
        }

        private static decimal ToPositiveDecimal(double value, string fieldName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0)
                throw new FaultException(fieldName + " must be greater than zero.");

            return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        }
    }

    [DataContract]
    public class NbpExchangeRateResponse
    {
        [DataMember(Name = "rates")]
        public NbpRate[] Rates { get; set; }
    }

    [DataContract]
    public class NbpRate
    {
        [DataMember(Name = "mid")]
        public double Mid { get; set; }
    }
}
