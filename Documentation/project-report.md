# Currency Exchange Office System - Short Report

## Objective

The goal of this project is to implement a network-based system that simulates an online currency exchange office.

## Components

- `ExchangeRateService` - WCF service containing exchange office business logic.
- `ExchangeRateServiceHost` - console application hosting the WCF service.
- `ExchangeRateClient` - console client application communicating with the WCF service.
- `Database` - schema documentation for persisted user, balance, and transaction data.

## Implemented Features

- Current exchange rate retrieval from the NBP API.
- Historical exchange rate retrieval from the NBP API.
- User account creation and selection.
- Virtual PLN account top-up.
- Balance checking for PLN and foreign currencies.
- Buying foreign currencies using PLN.
- Selling foreign currencies back to PLN.
- Transaction history storage and display.

## Data Persistence

The service creates a local database file automatically at runtime. The persisted data includes user accounts, balances, and exchange transactions.

## Notes

The system uses PLN as the base currency. Exchange-rate checks should use foreign currency codes such as `USD`, `EUR`, and `GBP`.

