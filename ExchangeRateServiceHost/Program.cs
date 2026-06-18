using System;
using System.ServiceModel;
using ExchangeRateService;

namespace ExchangeRateServiceHost
{
    class Program
    {
        static void Main(string[] args)
        {
            using (ServiceHost host = new ServiceHost(typeof(ExchangeRateService.ExchangeRateService)))
            {
                host.Open();
                Console.WriteLine("Exchange Rate Service is running...");
                Console.WriteLine("Press Enter to stop.");
                Console.ReadLine();
                host.Close();
            }
        }
    }
}
