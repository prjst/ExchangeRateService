# Currency Exchange Office System

## Course

Network Application Development

## Project Title

Currency Exchange Office System

## Author

Name: Orkhan Ibrahimli
Student ID: 68059

## Short Description

This project is a network-based currency exchange office system built with WCF and a console client application.

The WCF service provides the business logic for:

- retrieving current exchange rates from the National Bank of Poland API,
- retrieving historical exchange rates from the National Bank of Poland API,
- creating user accounts,
- topping up a virtual PLN balance,
- checking user currency balances,
- buying currencies,
- selling currencies,
- storing transaction history.

The application persists system data in a local file-backed database created automatically by the service. It stores:

- user account data,
- user currency balances,
- currency exchange transactions.

## Repository Structure

```text
ExchangeRateService
|
+-- ExchangeRateService
|   +-- WCF service source code and business logic
|
+-- ExchangeRateServiceHost
|   +-- Console host for the WCF service
|
+-- ExchangeRateClient
|   +-- Console client application
|
+-- Database
|   +-- Database schema documentation/script
|
+-- Documentation
|   +-- Short project report
|
+-- README.md
```

## Technologies Used

- C#
- .NET Framework 4.8
- WCF
- National Bank of Poland API
- Local persisted database file
- Visual Studio 2022

## How to Run

1. Open `ExchangeRateService.sln` in Visual Studio 2022.
2. Restore NuGet packages if Visual Studio asks for it.
3. Stop any already running `ExchangeRateServiceHost` or `ExchangeRateClient` windows.
4. Select **Build > Rebuild Solution**.
5. Start the service host:

```powershell
.\ExchangeRateServiceHost\bin\Debug\ExchangeRateServiceHost.exe
```

The host should display:

```text
Exchange Rate Service is running...
Press Enter to stop.
```

6. Keep the host window open.
7. Open a second terminal and start the client:

```powershell
.\ExchangeRateClient\bin\Debug\ExchangeRateClient.exe
```

8. In the client application:

- choose option `1` to create or select a user account,
- choose option `2` to top up PLN balance,
- choose option `4` or `5` to check exchange rates,
- choose option `6` to buy currency,
- choose option `7` to sell currency,
- choose option `8` to view transaction history.

Use foreign currency codes such as `USD`, `EUR`, or `GBP`. Do not use `PLN` as an exchange-rate code because PLN is the base currency.

## Data Storage

The service creates its local database file automatically when it runs. The generated file is stored in:

```text
ExchangeRateServiceHost\bin\Debug\App_Data\ExchangeOfficeDatabase.xml
```

This file is generated runtime data and is not required in the GitHub repository.

## External API

Exchange rates are retrieved from the official National Bank of Poland API:

https://api.nbp.pl/en.html
