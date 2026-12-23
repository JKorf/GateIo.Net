# ![GateIo.Net](https://github.com/JKorf/GateIo.Net/blob/07cc75279de9dc4b9c7dbcf4df6bf6a8cc3cf9ef/GateIo.Net/Icon/icon.png) GateIo.Net

[![.NET](https://img.shields.io/github/actions/workflow/status/JKorf/GateIo.Net/dotnet.yml?style=for-the-badge)](https://github.com/JKorf/GateIo.Net/actions/workflows/dotnet.yml) ![License](https://img.shields.io/github/license/JKorf/GateIo.Net?style=for-the-badge)
![Since](https://img.shields.io/badge/since-2024-brightgreen?style=for-the-badge)

[![Docs](https://img.shields.io/badge/Docs-GateIo.Net-1b7f50?style=for-the-badge)](https://cryptoexchange.jkorf.dev/docs/exchange-clients?library=GateIo.Net)

GateIo.Net is a client library for accessing the [Gate REST and Websocket API](https://www.gate.com/docs/developers/apiv4).
## Features
* Response data is mapped to descriptive models
* Input parameters and response values are mapped to discriptive enum values where possible
* High performance
* Automatic websocket (re)connection management
* Client side rate limiting
* Client side order book implementation
* Support for managing different accounts
* Extensive logging
* Support for different environments
* Easy integration with other exchange client based on the CryptoExchange.Net base library
* Native AOT support

## Documentation

The [GateIo.Net documentation](https://cryptoexchange.jkorf.dev/docs/exchange-clients?library=GateIo.Net) is the main resource for installing, configuring, and using the library.

| Resource | Description |
|--|--|
| [Client guide](https://cryptoexchange.jkorf.dev/docs/exchange-clients?library=GateIo.Net) | Installation, REST and WebSocket clients, authentication, dependency injection, error handling, and advanced features |
| [Examples](https://cryptoexchange.jkorf.dev/docs/exchange-clients/examples?library=GateIo.Net) | Common REST and WebSocket operations |
| [API reference](https://cryptoexchange.jkorf.dev/docs/exchange-clients/reference?library=GateIo.Net) | Client interfaces, methods, and properties |
| [Shared API guide](https://cryptoexchange.jkorf.dev/docs/shared-api) | Common interfaces and models for working with multiple exchanges |

## Supported Frameworks
The library is targeting both `.NET Standard 2.0` and `.NET Standard 2.1` for optimal compatibility, as well as the latest dotnet versions to use the latest framework features.

|.NET implementation|Version Support|
|--|--|
|.NET Core|`2.0` and higher|
|.NET Framework|`4.6.1` and higher|
|Mono|`5.4` and higher|
|Xamarin.iOS|`10.14` and higher|
|Xamarin.Android|`8.0` and higher|
|UWP|`10.0.16299` and higher|
|Unity|`2018.1` and higher|

## Install the library

### NuGet
[![NuGet version](https://img.shields.io/nuget/v/GateIo.net.svg?style=for-the-badge)](https://www.nuget.org/packages/GateIo.Net)  [![Nuget downloads](https://img.shields.io/nuget/dt/GateIo.Net.svg?style=for-the-badge)](https://www.nuget.org/packages/GateIo.Net)

	dotnet add package GateIo.Net

### GitHub packages
GateIo.Net is available on [GitHub packages](https://github.com/JKorf/GateIo.Net/pkgs/nuget/GateIo.Net). You'll need to add `https://nuget.pkg.github.com/JKorf/index.json` as a NuGet package source.

### Download release
[![GitHub Release](https://img.shields.io/github/v/release/JKorf/GateIo.Net?style=for-the-badge&label=GitHub)](https://github.com/JKorf/GateIo.Net/releases)

The NuGet package files are added along side the source with the latest GitHub release which can found [here](https://github.com/JKorf/GateIo.Net/releases).


## How to use
*Basic request:*
```csharp
// Get the ETH/USDT ticker via rest request
var restClient = new GateIoRestClient();
var tickerResult = await restClient.SpotApi.ExchangeData.GetTickersAsync("ETH_USDT");
var lastPrice = tickerResult.Data.First().LastPrice;
```

*Place order:*
```csharp
var restClient = new GateIoRestClient(opts => {
	opts.ApiCredentials = new GateIoCredentials("APIKEY", "APISECRET");
});

// Place Limit order to go long for 10 contracts of ETH/USDT at 2000
var orderResult = await restClient.PerpetualFuturesApi.Trading.PlaceOrderAsync(
    "usdt",
    "ETH_USDT",
    OrderSide.Buy,
    10,
    price: 2000);
```

*WebSocket subscription:*
```csharp
// Subscribe to ETH/USDT ticker updates via the websocket API
var socketClient = new GateIoSocketClient();
var tickerSubscriptionResult = socketClient.SpotApi.SubscribeToTickerUpdatesAsync("ETH_USDT", data =>
{
	var lastPrice = data.Data.LastPrice;
});
```

For more examples and explanations, continue with the [GateIo.Net documentation](https://cryptoexchange.jkorf.dev/docs/exchange-clients?library=GateIo.Net) or browse the [compilable repository examples](https://github.com/JKorf/GateIo.Net/tree/main/Examples).

## AI documentation

- [Library skill](.claude/skills/gateio-net/SKILL.md): Consumer guidance and API references.
- [Repository instructions](AGENTS.md): Development workflow and documentation ownership.
- [llms.txt](llms.txt): Local documentation index.
- [Complete examples](Examples/ai-friendly/): Programs compiled by the documentation test.

## Shared / unified API

The CryptoExchange.Net [Shared API V2](https://cryptoexchange.jkorf.dev/docs/shared-api) provides exchange-agnostic interfaces and models for common operations such as retrieving tickers, order books and balances, placing orders, and subscribing to market updates.

V2 uses a strict interface per capability. The `SharedApi` property on each API surface therefore exposes only the operations or subscriptions that surface actually supports. `IGateIoSharedApiClient` groups the exchange's Shared API surfaces for dependency injection and runtime capability lookup.

### Access a strict capability

```csharp
using GateIo.Net.Clients;
using CryptoExchange.Net.SharedApis;

using var restClient = new GateIoRestClient();
IGetTickerRest tickerClient = restClient.SpotApi.SharedApi;

var symbol = new SharedSymbol(TradingMode.Spot, "ETH", "USDT");
var result = await tickerClient.GetTickerAsync(
    new GetTickerRequest(symbol));

if (!result.Success)
{
    Console.WriteLine(result.Error);
    return;
}

Console.WriteLine(result.Data.LastPrice);
```

The request and response models belong to `CryptoExchange.Net.SharedApis`, so the same operation can accept another exchange's `IGetTickerRest` implementation. When using dependency injection, inject `IGateIoSharedApiClient` to access all of the exchange's Shared API surfaces or inject a capability such as `IGetTickerRest` directly. Use `GetCapability` on the aggregate when the operation, transport, or trading mode is selected at runtime.

## CryptoExchange.Net
GateIo.Net is based on the [CryptoExchange.Net](https://github.com/JKorf/CryptoExchange.Net) base library. Other exchange API implementations based on the CryptoExchange.Net base library are available and follow the same logic.

CryptoExchange.Net also provides [shared access to different exchange APIs](https://cryptoexchange.jkorf.dev/docs/shared-api).

|Exchange|Repository|Nuget|
|--|--|--|
|Aster|[JKorf/Aster.Net](https://github.com/JKorf/Aster.Net)|[![Nuget version](https://img.shields.io/nuget/v/JKorf.Aster.net.svg?style=flat-square)](https://www.nuget.org/packages/JKorf.Aster.Net)|
|Binance|[JKorf/Binance.Net](https://github.com/JKorf/Binance.Net)|[![Nuget version](https://img.shields.io/nuget/v/Binance.net.svg?style=flat-square)](https://www.nuget.org/packages/Binance.Net)|
|BingX|[JKorf/BingX.Net](https://github.com/JKorf/BingX.Net)|[![Nuget version](https://img.shields.io/nuget/v/JK.BingX.net.svg?style=flat-square)](https://www.nuget.org/packages/JK.BingX.Net)|
|Bitfinex|[JKorf/Bitfinex.Net](https://github.com/JKorf/Bitfinex.Net)|[![Nuget version](https://img.shields.io/nuget/v/Bitfinex.net.svg?style=flat-square)](https://www.nuget.org/packages/Bitfinex.Net)|
|Bitget|[JKorf/Bitget.Net](https://github.com/JKorf/Bitget.Net)|[![Nuget version](https://img.shields.io/nuget/v/JK.Bitget.net.svg?style=flat-square)](https://www.nuget.org/packages/JK.Bitget.Net)|
|Bitstamp|[JKorf/Bitstamp.Net](https://github.com/JKorf/Bitstamp.Net)|[![Nuget version](https://img.shields.io/nuget/v/Bitstamp.Net.svg?style=flat-square)](https://www.nuget.org/packages/Bitstamp.Net)|
|Bitunix|[JKorf/Bitunix.Net](https://github.com/JKorf/Bitunix.Net)|[![Nuget version](https://img.shields.io/nuget/v/Bitunix.Net.svg?style=flat-square)](https://www.nuget.org/packages/Bitunix.Net)|
|Bitvavo|[JKorf/Bitvavo.Net](https://github.com/JKorf/Bitvavo.Net)|[![Nuget version](https://img.shields.io/nuget/v/JKorf.Bitvavo.Net.svg?style=flat-square)](https://www.nuget.org/packages/JKorf.Bitvavo.Net)|
|BloFin|[JKorf/BloFin.Net](https://github.com/JKorf/BloFin.Net)|[![Nuget version](https://img.shields.io/nuget/v/BloFin.net.svg?style=flat-square)](https://www.nuget.org/packages/BloFin.Net)|
|Bybit|[JKorf/Bybit.Net](https://github.com/JKorf/Bybit.Net)|[![Nuget version](https://img.shields.io/nuget/v/Bybit.net.svg?style=flat-square)](https://www.nuget.org/packages/Bybit.Net)|
|Coinbase|[JKorf/Coinbase.Net](https://github.com/JKorf/Coinbase.Net)|[![Nuget version](https://img.shields.io/nuget/v/JKorf.Coinbase.Net.svg?style=flat-square)](https://www.nuget.org/packages/JKorf.Coinbase.Net)|
|CoinGecko|[JKorf/CoinGecko.Net](https://github.com/JKorf/CoinGecko.Net)|[![Nuget version](https://img.shields.io/nuget/v/CoinGecko.net.svg?style=flat-square)](https://www.nuget.org/packages/CoinGecko.Net)|
|CoinW|[JKorf/CoinW.Net](https://github.com/JKorf/CoinW.Net)|[![Nuget version](https://img.shields.io/nuget/v/CoinW.net.svg?style=flat-square)](https://www.nuget.org/packages/CoinW.Net)|
|Crypto.com|[JKorf/CryptoCom.Net](https://github.com/JKorf/CryptoCom.Net)|[![Nuget version](https://img.shields.io/nuget/v/CryptoCom.net.svg?style=flat-square)](https://www.nuget.org/packages/CryptoCom.Net)|
|DeepCoin|[JKorf/DeepCoin.Net](https://github.com/JKorf/DeepCoin.Net)|[![Nuget version](https://img.shields.io/nuget/v/DeepCoin.net.svg?style=flat-square)](https://www.nuget.org/packages/DeepCoin.Net)|
|HTX|[JKorf/HTX.Net](https://github.com/JKorf/HTX.Net)|[![Nuget version](https://img.shields.io/nuget/v/JKorf.HTX.Net.svg?style=flat-square)](https://www.nuget.org/packages/JKorf.HTX.Net)|
|HyperLiquid|[JKorf/HyperLiquid.Net](https://github.com/JKorf/HyperLiquid.Net)|[![Nuget version](https://img.shields.io/nuget/v/HyperLiquid.Net.svg?style=flat-square)](https://www.nuget.org/packages/HyperLiquid.Net)|
|Kraken|[JKorf/Kraken.Net](https://github.com/JKorf/Kraken.Net)|[![Nuget version](https://img.shields.io/nuget/v/KrakenExchange.net.svg?style=flat-square)](https://www.nuget.org/packages/KrakenExchange.Net)|
|Kucoin|[JKorf/Kucoin.Net](https://github.com/JKorf/Kucoin.Net)|[![Nuget version](https://img.shields.io/nuget/v/Kucoin.net.svg?style=flat-square)](https://www.nuget.org/packages/Kucoin.Net)|
|LBank|[JKorf/LBank.Net](https://github.com/JKorf/LBank.Net)|[![Nuget version](https://img.shields.io/nuget/v/LBank.net.svg?style=flat-square)](https://www.nuget.org/packages/LBank.Net)|
|Lighter|[JKorf/Lighter.Net](https://github.com/JKorf/Lighter.Net)|[![Nuget version](https://img.shields.io/nuget/v/JKorf.Lighter.net.svg?style=flat-square)](https://www.nuget.org/packages/JKorf.Lighter.Net)|
|Mexc|[JKorf/Mexc.Net](https://github.com/JKorf/Mexc.Net)|[![Nuget version](https://img.shields.io/nuget/v/JK.Mexc.net.svg?style=flat-square)](https://www.nuget.org/packages/JK.Mexc.Net)|
|OKX|[JKorf/OKX.Net](https://github.com/JKorf/OKX.Net)|[![Nuget version](https://img.shields.io/nuget/v/JK.OKX.net.svg?style=flat-square)](https://www.nuget.org/packages/JK.OKX.Net)|
|Pionex|[JKorf/Pionex.Net](https://github.com/JKorf/Pionex.Net)|[![Nuget version](https://img.shields.io/nuget/v/Pionex.net.svg?style=flat-square)](https://www.nuget.org/packages/Pionex.Net)|
|Polymarket|[JKorf/Polymarket.Net](https://github.com/JKorf/Polymarket.Net)|[![Nuget version](https://img.shields.io/nuget/v/Polymarket.net.svg?style=flat-square)](https://www.nuget.org/packages/Polymarket.Net)|
|Tapbit|[JKorf/Tapbit.Net](https://github.com/JKorf/Tapbit.Net)|[![Nuget version](https://img.shields.io/nuget/v/Tapbit.net.svg?style=flat-square)](https://www.nuget.org/packages/Tapbit.Net)|
|Toobit|[JKorf/Toobit.Net](https://github.com/JKorf/Toobit.Net)|[![Nuget version](https://img.shields.io/nuget/v/Toobit.net.svg?style=flat-square)](https://www.nuget.org/packages/Toobit.Net)|
|Upbit|[JKorf/Upbit.Net](https://github.com/JKorf/Upbit.Net)|[![Nuget version](https://img.shields.io/nuget/v/JKorf.Upbit.net.svg?style=flat-square)](https://www.nuget.org/packages/JKorf.Upbit.Net)|
|Weex|[JKorf/Weex.Net](https://github.com/JKorf/Weex.Net)|[![Nuget version](https://img.shields.io/nuget/v/Weex.net.svg?style=flat-square)](https://www.nuget.org/packages/Weex.Net)|
|WhiteBit|[JKorf/WhiteBit.Net](https://github.com/JKorf/WhiteBit.Net)|[![Nuget version](https://img.shields.io/nuget/v/WhiteBit.net.svg?style=flat-square)](https://www.nuget.org/packages/WhiteBit.Net)|
|XT|[JKorf/XT.Net](https://github.com/JKorf/XT.Net)|[![Nuget version](https://img.shields.io/nuget/v/XT.net.svg?style=flat-square)](https://www.nuget.org/packages/XT.Net)|

When using multiple of these API's the [CryptoClients.Net](https://github.com/JKorf/CryptoClients.Net) package can be used which combines this and the other packages and allows easy access to all exchange API's.

## Discord
[![Nuget version](https://img.shields.io/discord/847020490588422145?style=for-the-badge)](https://discord.gg/MSpeEtSY8t)
A Discord server is available [here](https://discord.gg/MSpeEtSY8t). For discussion and/or questions around the CryptoExchange.Net and implementation libraries, feel free to join.

## Supported functionality
The following modules are supported of the latest V4 API.
### Account & Margin
|API|Supported|Location|
|--|--:|--|
|Withdrawal|✓|`restClient.SpotApi.Account`|
|Wallet|✓|`restClient.SpotApi.Account`|
|Subaccount|X||
|Unified|✓|`restClient.SpotApi.Account` / `restClient.SpotApi.ExchangeData`|
|Margin|✓|`restClient.SpotApi.Account` / `restClient.SpotApi.ExchangeData`|
|Marginuni|✓|`restClient.SpotApi.Account` / `restClient.SpotApi.ExchangeData`|
|Flash_swap|X||
|Earnuni|X||
|Collateral-Loan|X||
|Multi-Collateral-Loan|X||
|Earn|X||
|Account|✓|`restClient.SpotApi.Account`|
|Rebates|X||

### Spot Rest
|API|Supported|Location|
|--|--:|--|
|Account|✓|`restClient.SpotApi.Account`|
|Public data|✓|`restClient.SpotApi.ExchangeData`|
|Trading|✓|`restClient.SpotApi.Trading`|

### Spot Websocket
|API|Supported|Location|
|--|--:|--|
|Public data|✓|`socketClient.SpotApi`|
|Trading|✓|`socketClient.SpotApi`|

### Perpetual Futures Rest
|API|Supported|Location|
|--|--:|--|
|Account|✓|`restClient.PerpetualFuturesApi.Account`|
|Public data|✓|`restClient.PerpetualFuturesApi.ExchangeData`|
|Trading|✓|`restClient.PerpetualFuturesApi.Trading`|

### Perpetual Futures Websocket
|API|Supported|Location|
|--|--:|--|
|Public data|✓|`socketClient.PerpetualFuturesApi`|
|Trading|✓|`socketClient.PerpetualFuturesApi`|

### Delivery Futures
|API|Supported|Location|
|--|--:|--|
|*|X||

### Options
|API|Supported|Location|
|--|--:|--|
|*|X||

## Support the project
Any support is greatly appreciated.

### Donate
Make a one time donation in a crypto currency of your choice. If you prefer to donate in a different currency or network send me a message.
   
**USDT (TRX)**  TKigKeJPXZYyMVDgMyXxMf17MWYia92Rjd

### Sponsor
Alternatively, sponsor me on Github using [Github Sponsors](https://github.com/sponsors/JKorf).

## Disclaimer

GateIo.Net is developed with care, and efforts are made to address issues as they’re discovered. Bugs can still occur. To the extent permitted by applicable law, no responsibility is accepted for any loss of funds arising from use of the library.

GateIo.Net may include a default client reference on supported order requests. Gate.io may use this reference to provide compensation that supports ongoing development and maintenance. The reference serves as attribution at no additional cost to you.

## Release notes
* Version 4.14.0 - 23 Dec 2026
    * Added NANO/XNO asset alias so Shared API spot symbols for Nano resolve to NANO_USDT
    * Fixed GetOrderAsync and CancelOrderAsync request definition caching

* Version 4.13.0 - 17 Dec 2026
    * Updated CryptoExchange.Net to v13.9.0
    * Updated Shared API implementations to Lazy to reduce overhead when not used
    * Added Isin and TokenIsin to GateIoTokenizedSecurityInfo model
    * Updated WithdrawalStatus Enum values

* Version 4.12.0 - 08 Dec 2026
    * Updated CryptoExchange.Net to v13.6.0
    * Added CurrentTime to GateIoPerpTicker model
    * Added Shared API SubscribeToIncrementalOrderBookUpdatesAsync implementation
    * Added GateIoClientOrderBookFactory and IClientOrderBookFactory DI service
    * Added TokenizedSecurityInfo to GateIoAsset model
    * Updated GateIoPerpOrderBook Timestamp and UpdateTime to ns fields
    * Updated default Shared API order book limits to the max available limit

* Version 4.11.0 - 27 Nov 2026
    * Updated CryptoExchange.Net to v13.4.0
    * Added milliseconds timestamp properties to GateIoPerpOrder, GateIoPerpUserTrade models
    * Fixed some websocket routing issues

* Version 4.10.0 - 17 Nov 2026
    * Updated CryptoExchange.Net to v13.3.0
    * Updated GateIoPerpBookTickerUpdate to use nullable decimal for price and quantity properties

* Version 4.9.0 - 23 Oct 2026
    * Updated CryptoExchange.Net to v13.2.2
    * Updated quantity parameter on restClient.PerpetualFuturesApi.Trading.EditOrderAsync from int to decimal

* Version 4.8.0 - 30 Sep 2026
    * Updated CryptoExchange.Net to V13.1.0
    * Added Categories to GateIoAsset model, updated Shared API GetSpotSymbolsAsync asset type mapping
    * Added Futures SubscribeToContractInfoUpdatesAsync subscription
    * Added Futures SubscribeToMarketAdlUpdatesAsync subscription
    * Added tradeQuote parameter to Spot PlaceOrderAsync, PlaceMultipleOrdersAsync, CancelAllOrdersAsync endpoints, added TradeQuote to response models
    * Updated GetPositionAsync response type to array

* Version 4.7.0 - 24 Sep 2026
    * Updated CryptoExchange.Net to v13.0.0
    * Shared APIs
      * Added SharedApi V2 support
      * Added `.SharedApi` property to clients
      * Added `(I)GateIoSharedApiClient` containing all V2 SharedApi references
      * Added `SharedApi` to `GateIoOptions` to provide SharedApi related options
      * See https://cryptoexchange.jkorf.dev/docs/shared-api?sharedApiVersion=v2 for more info about the V2 update and https://github.com/JKorf/CryptoExchange.Net/blob/master/docs/SHARED_API_V2_MIGRATION.md for migrating from V1
      * SharedApi V1 will still be supported 
    * Rate limiting
      * Added rate limit admission callback to client options to allow rate limit admission ruling on request definition
      * Added `WithRateLimitAdmissionAsync` to client to allow rate limit admission ruling on a specific request
      * Update rate limit safety margin logic
      * Fixed some rate limit calculation issues
    * Request coalescing
      * Sending identical public GET requests on the same client at the same time will only send a single request to the server and use the same response
      * Coalescing is enabled by default and can be disabled with the `RequestCoalescingEnabled` client option
    * Added Suspend value to ContractStatus Enum
    * Added Leverage property GateIoPerpOrder model
    * Added EffectiveLeverage and MarginMode to GateIoPositionUpdate model
    * Updated MaxTradeSize from long to decimal type in GateIoPosition model
    * Renamed PerpetualFuturesApi.Account.GetLedgerAsync page parameter to offset

* Version 4.6.1 - 01 Sep 2026
    * Updated CryptoExchange.Net to v12.5.1
    * Fixed restClient.SpotApi.Trading.EditOrderAsync request signature

* Version 4.6.0 - 21 Aug 2026
    * Updated to CryptoExchange.Net v12.5.0
    * Added Shared ISpotOrderManagementSocketClient, IFuturesOrderManagementSocketClient implementations
    * Added UpperPriceLimitPercentage, LowerPriceLimitPercentage to SharedSpotSymbol mapping
    * Added MakerFeePercentage, TakerFeePercentage, LowerFundingCap, UpperFundingCap , UpperPriceLimitPercentage, LowerPriceLimitPercentage to SharedFuturesSymbol mapping

* Version 4.5.0 - 14 Aug 2026
    * Added DelistingTime, DelistedTime to GateIoPerpFuturesContract model
    * Added Timestamp to GateIoPerpConstituent model, Price to GateIoPerpConstituentReference model
    * Added Status, DelistTime to GateIoLendingSymbol model
    * Fixed Shared GetKlinesAsync limit getting send in combination with timestamps

* Version 4.4.0 - 29 Jul 2026
    * Updated CryptoExchange.Net to version 12.4.0
    * Added calculation of AveragePrice on Shared order models if data is available and AveragePrice is not set
    * Added DebuggerDisplay attributes to Result models
    * Added AveragePrice property to SharedQuantity model
    * Added Prelaunch value to ContractStatus enum
    * Updated SharedFuturesTicker, SharedSpotTicker, SharedTrade and SharedKline to use SharedOrderQuantity for volumes/quantities
    * Fixed restClient.PerpetualFuturesApi.Trading.PlaceTriggerOrderAsync quantity serialization

* Version 4.3.0 - 21 Jul 2026
    * Updated CryptoExchange.Net to v12.2.0 
    * Added SpotSymbolCatalog to Shared ISpotSymbolRestClient interface
    * Added FuturesSymbolCatalog to Shared IFuturesSymbolRestClient interface
    * Added BaseAssetType, BaseAssetSubType, QuoteAssetType and QuoteAssetSubType to GetSymbolsRequest model
    * Added DisplayName to SharedSpotSymbol and SharedFuturesSymbol models
    * Added BaseAssetType, BaseAssetSubType, QuoteAssetType and QuoteAssetSubType to SharedSpotSymbol and SharedFuturesSymbol models
    * Added DebuggerDisplay attributes to Shared models
    * Added LastFundingRate to GateIoPerpContractStats model

* Version 4.2.0 - 13 Jul 2026
    * Support decimal quantities for perpetual future socket events 

* Version 4.1.0 - 09 Jul 2026
    * Updated CryptoExchange.Net to v12.1.0
    * Added FailureReason, Type and FinalTimestamp to GateIoWithdrawal
    * Added StTag, Slippage, MaxMarketOrderQuantity and MaxMarketOrderValue to GateIoSymbol model
    * Added BizInfo and AmendText to GateIoPerpUserTrade model
    * Added ChangePrice and QuantoMultiplier to GateIoPerpTicker model
    * Added Leverage, VoucherId, MarginMode to GateIoPerpPositionClose model, timestamp now maps to microseconds timestamp
    * Added UpdateId And BizInfo to GateIoPerpLedgerEntry model
    * Added RpiMakerFee to GateIoPerpFee model
    * Added Weight to GateIoPerpConstituent model
    * Added MinWithdrawQuantity to GateIoNetwork model
    * Added RpiMakerFee, RpiMm and PointType to GateIoFeeRate model
    * Added MemeBox, Options and Payment to GateIoAccountValuation model
    * Added TierExpireTime and SpotCopyTradingRole to GateIoAccountInfo model
    * Added missing enums values
    * Added MarketOrderSlipRatio, MarginMode, TakeProfitTriggerPrice, StopLossTriggerPrice, TakeProfitBboType and StopLossBboType to GateIoPerpOrder model
    * Added RefundStatus to GateIoDeposit model
    * Added HedgeStatus, HedgedSize and UnhedgedSize to GateIoPosition model
    * Updated restClient.SpotApi.Account.GetSavedAddressAsync asset parameter to optional, added verified parameter
    * Updated GateIoPosition with missing properties
    * Updated GateIoPerpTriggerOrder model with missing properties
    * Updated GateIoPerpFuturesContract with missing properties
    * Updated GateIoPerpContractStats model with missing properties
    * Updated GateIoFuturesAccount model with missing properties
    * Updated documentation links

* Version 4.0.0 - 29 Jun 2026
    * Result types:
      * (Web)CallResult types are replaced by HttpResult, WebSocketResult and QueryResult with the same logic
      * WebSocketResult and QueryResult now return additional info for websocket operations
      * Updated result types to record type
      * Removed implicit result type conversion to bool, `if (result)` no longer works, instead use `if (result.Success)`
      * Fixed result object nullability hinting, for example Data might be null if Success isn't checked for true
    * Clients:
      * Added ToString overrides on base API types
      * Added Exchange property on BaseApiClient
      * Added ApiCredentials property on Api clients
      * Updated ILogger source from client name to topic specific client name
      * Removed logging from client creation
      * Fixed issue in SocketApiClient.GetSocketConnection causing requests to always wait the full max 10 seconds when there was a reconnecting socket
    * Shared APIs:
      * Added missing dedicated option types
      * Added Discover method on ISharedClient interface, returning info on supported capabilities and operations
      * Added ResetStaticExchangeParameters method on ExchangeParameters
      * Added Status property to SharedWithdrawal model
      * Added TradingModes property to SharedBalance model
      * Updated Shared ExchangeParameters parameter names to be case insensitive
      * Updated code comments
      * Replaced ExchangeResult with ExchangeCallResult type
      * Removed TradingMode from the response model, only maintained on models where it makes sense
    * Added async streaming on UserDataTracker items with StreamUpdatesAsync
    * Added cancellation token support to UserDataTracker starting
    * Added SupportedEnvironments property to PlatformInfo
    * Added Clear() method on UserClientProvider to clear all cached clients
    * Added setter to GateIoExchange.RateLimiter to allow custom rate limit settings
    * Updated Perpetual futures quantity/size parameters and properties to decimal types
    * Various small performance improvements
    * Fixed websocket connection attempts counting towards rate limit even when server could not be reached
