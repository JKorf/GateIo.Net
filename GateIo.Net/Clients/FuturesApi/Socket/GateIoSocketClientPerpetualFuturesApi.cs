using System;
using System.Threading;
using System.Threading.Tasks;
using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.Clients;
using CryptoExchange.Net.Converters.MessageParsing;
using CryptoExchange.Net.Interfaces;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.Sockets;
using GateIo.Net.Objects.Models;
using Microsoft.Extensions.Logging;
using GateIo.Net.Objects.Options;
using GateIo.Net.Objects.Sockets.Subscriptions;
using GateIo.Net.Interfaces.Clients.PerpetualFuturesApi;
using CryptoExchange.Net;
using CryptoExchange.Net.Converters.SystemTextJson;
using System.Collections.Generic;
using System.Linq;
using GateIo.Net.Enums;
using GateIo.Net.Objects.Internal;
using GateIo.Net.Objects.Sockets;
using CryptoExchange.Net.SharedApis;
using System.Net.WebSockets;
using CryptoExchange.Net.Objects.Errors;
using CryptoExchange.Net.Converters.MessageParsing.DynamicConverters;
using GateIo.Net.Clients.MessageHandlers;
using CryptoExchange.Net.Sockets.Default;
using CryptoExchange.Net.Sockets.Interfaces;

namespace GateIo.Net.Clients.FuturesApi
{
    /// <summary>
    /// Client providing access to the GateIo futures websocket Api
    /// </summary>
    internal partial class GateIoSocketClientPerpetualFuturesApi : SocketApiClient<GateIoEnvironment, GateIoAuthenticationProvider, GateIoCredentials>, IGateIoSocketClientPerpetualFuturesApi
    {
        #region fields
        private readonly Lazy<GateIoSocketClientPerpetualFuturesSharedApi> _sharedApi;

        private readonly bool _demoTrading;

        private new GateIoSocketOptions ClientOptions => (GateIoSocketOptions)base.ClientOptions;
        #endregion

        #region constructor/destructor

        /// <summary>
        /// ctor
        /// </summary>
        internal GateIoSocketClientPerpetualFuturesApi(ILoggerFactory? loggerFactory, GateIoSocketOptions options) :
            base(loggerFactory, GateIoExchange.Metadata.Id, options.Environment.FuturesSocketClientAddress!, options, options.PerpetualFuturesOptions)
        {
            _demoTrading = options.Environment.Name == TradeEnvironmentNames.Testnet;

            _sharedApi = new(() => new GateIoSocketClientPerpetualFuturesSharedApi(this));

            RegisterPeriodicQuery(
                "Ping",
                TimeSpan.FromSeconds(30),
                x => new GateIoPingQuery("futures.ping"),
                (connection, result) =>
                {
                    if (result.Error?.ErrorType == ErrorType.Timeout)
                    {
                        // Ping timeout, reconnect
                        _logger.LogWarning("[Sckt {SocketId}] Ping response timeout, reconnecting", connection.SocketId);
                        _ = connection.TriggerReconnectAsync();
                    }
                });
        }
        #endregion

        /// <inheritdoc />
        protected override IMessageSerializer CreateSerializer() => new SystemTextJsonMessageSerializer(SerializerOptions.WithConverters(GateIoExchange._serializerContext));

        public override ISocketMessageHandler CreateMessageConverter(WebSocketMessageType messageType) => new GateIoSocketFuturesMessageHandler();

        public IGateIoSocketClientPerpetualFuturesApiShared SharedClient => _sharedApi.Value;
        public IGateIoSocketClientPerpetualFuturesSharedApi SharedApi => _sharedApi.Value;

        /// <inheritdoc />
        protected override GateIoAuthenticationProvider CreateAuthenticationProvider(GateIoCredentials credentials)
            => new GateIoAuthenticationProvider(credentials);

        /// <inheritdoc />
        protected override WebSocketParameters GetWebSocketParameters(string address)
        {
            var parameters = base.GetWebSocketParameters(address);
            parameters.Headers["X-Gate-Size-Decimal"] = "1";
            return parameters;
        }

        protected override bool RouteIsCompatible(string route1, string route2)
        {
            // 2 different interval contract stats subscriptions can't be identified from eachother, force them on different routes
            if (route1.StartsWith("futures.contract_stats")
                && route1 == route2)
            {
                return false;
            }

            return true;
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToTradeUpdatesAsync(string settlementAsset, string contract, Action<DataEvent<GateIoPerpTradeUpdate[]>> onMessage, CancellationToken ct = default)
            => await SubscribeToTradeUpdatesAsync(settlementAsset, [contract], onMessage, ct).ConfigureAwait(false);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToTradeUpdatesAsync(string settlementAsset, IEnumerable<string> contracts, Action<DataEvent<GateIoPerpTradeUpdate[]>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpTradeUpdate[]>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpTradeUpdate[]>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithSymbol(data.Result.First().Contract)
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoSubscription<GateIoPerpTradeUpdate[]>(_logger, this, "futures.trades", contracts.ToArray(), contracts.ToArray(), internalHandler, false);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToTickerUpdatesAsync(string settlementAsset, string contract, Action<DataEvent<GateIoPerpTickerUpdate[]>> onMessage, CancellationToken ct = default)
            => await SubscribeToTickerUpdatesAsync(settlementAsset, [contract], onMessage, ct).ConfigureAwait(false);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToTickerUpdatesAsync(string settlementAsset, IEnumerable<string> contracts, Action<DataEvent<GateIoPerpTickerUpdate[]>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpTickerUpdate[]>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpTickerUpdate[]>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithSymbol(data.Result.First().Contract)
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoSubscription<GateIoPerpTickerUpdate[]>(_logger, this, "futures.tickers", contracts.ToArray(), contracts.ToArray(), internalHandler, false);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToBookTickerUpdatesAsync(string settlementAsset, string contract, Action<DataEvent<GateIoPerpBookTickerUpdate>> onMessage, CancellationToken ct = default)
            => await SubscribeToBookTickerUpdatesAsync(settlementAsset, [contract], onMessage, ct).ConfigureAwait(false);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToBookTickerUpdatesAsync(string settlementAsset, IEnumerable<string> contracts, Action<DataEvent<GateIoPerpBookTickerUpdate>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpBookTickerUpdate>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpBookTickerUpdate>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithSymbol(data.Result.Contract)
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoSubscription<GateIoPerpBookTickerUpdate>(_logger, this, "futures.book_ticker", contracts.ToArray(), contracts.ToArray(), internalHandler, false);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToOrderBookV2UpdatesAsync(string settlementAsset, string contract, int depth, Action<DataEvent<GateIoPerpOrderBookV2Update>> onMessage, CancellationToken ct = default)
        {
            depth.ValidateIntValues(nameof(depth), 50, 400);

            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpOrderBookV2Update>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpOrderBookV2Update>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(data.Result.Full ? SocketUpdateType.Snapshot : SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithSymbol(contract)
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoSubscription<GateIoPerpOrderBookV2Update>(_logger, this, "futures.obu", [contract + depth],  new[] { $"ob.{contract}.{depth}" }, internalHandler, false);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToOrderBookUpdatesAsync(string settlementAsset, string contract, int updateMs, int depth, Action<DataEvent<GateIoPerpOrderBookUpdate>> onMessage, CancellationToken ct = default)
        {
            updateMs.ValidateIntValues(nameof(updateMs), 20, 100);
            depth.ValidateIntValues(nameof(depth), 20, 50, 100);

            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpOrderBookUpdate>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpOrderBookUpdate>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(data.Result.Full ? SocketUpdateType.Snapshot : SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithSymbol(data.Result.Contract)
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoSubscription<GateIoPerpOrderBookUpdate>(_logger, this, "futures.order_book_update", [contract + depth], new[] { contract, updateMs + "ms", depth.ToString() }, internalHandler, false);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToKlineUpdatesAsync(string settlementAsset, string contract, KlineInterval interval, Action<DataEvent<GateIoPerpKlineUpdate[]>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpKlineUpdate[]>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpKlineUpdate[]>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithSymbol(data.Result.First().Contract)
                        .WithStreamId(data.Channel)
                    );
            });

            var intervalStr = EnumConverter.GetString(interval);
            var subscription = new GateIoSubscription<GateIoPerpKlineUpdate[]>(_logger, this, "futures.candlesticks", [contract + intervalStr],  new[] { intervalStr, contract }, internalHandler, false);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToContractStatsUpdatesAsync(string settlementAsset, string contract, KlineInterval interval, Action<DataEvent<GateIoPerpContractStats>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpContractStats>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpContractStats>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithSymbol(data.Result.Contract)
                        .WithStreamId(data.Channel)
                    );
            });

            var intervalStr = EnumConverter.GetString(interval);
            var subscription = new GateIoSubscription<GateIoPerpContractStats>(_logger, this, "futures.contract_stats", [contract], new[] { contract, intervalStr }, internalHandler, false);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToContractInfoUpdatesAsync(string settlementAsset, Action<DataEvent<GateIoPerpContractInfo>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpContractInfo>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpContractInfo>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(data.Event == "all" ? SocketUpdateType.Snapshot : SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithSymbol(data.Result.Contract)
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoSubscription<GateIoPerpContractInfo>(_logger, this, "futures.contract_info", null, ["!all"], internalHandler, false);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToContractInfoUpdatesAsync(string settlementAsset, IEnumerable<string> contracts, Action<DataEvent<GateIoPerpContractInfo>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpContractInfo>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpContractInfo>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(data.Event == "all" ? SocketUpdateType.Snapshot : SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithSymbol(data.Result.Contract)
                        .WithStreamId(data.Channel)
                    );
            });

            var contractsArray = contracts.ToArray();
            var subscription = new GateIoSubscription<GateIoPerpContractInfo>(_logger, this, "futures.contract_info", contractsArray, contractsArray, internalHandler, false);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToMarketAdlUpdatesAsync(string settlementAsset, Action<DataEvent<GateIoPerpAdlUpdate>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpAdlUpdate>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpAdlUpdate>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(data.Event == "all" ? SocketUpdateType.Snapshot : SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithSymbol(data.Result.Contract)
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoSubscription<GateIoPerpAdlUpdate>(_logger, this, "futures.adl_warning", null, ["!all"], internalHandler, false);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToMarketAdlUpdatesAsync(string settlementAsset, IEnumerable<string> contracts, Action<DataEvent<GateIoPerpAdlUpdate>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpAdlUpdate>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpAdlUpdate>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(data.Event == "all" ? SocketUpdateType.Snapshot : SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithSymbol(data.Result.Contract)
                        .WithStreamId(data.Channel)
                    );
            });

            var contractsArray = contracts.ToArray();
            var subscription = new GateIoSubscription<GateIoPerpAdlUpdate>(_logger, this, "futures.adl_warning", contractsArray, contractsArray, internalHandler, false);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToOrderUpdatesAsync(long userId, string settlementAsset, Action<DataEvent<GateIoPerpOrder[]>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpOrder[]>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpOrder[]>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoAuthSubscription<GateIoPerpOrder[]>(_logger, this, "futures.orders", new[] { "futures.orders" }, new[] { userId.ToString(), "!all" }, internalHandler);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToUserTradeUpdatesAsync(long userId, string settlementAsset, Action<DataEvent<GateIoPerpUserTrade[]>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpUserTrade[]>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpUserTrade[]>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoAuthSubscription<GateIoPerpUserTrade[]>(_logger, this, "futures.usertrades", new[] { "futures.usertrades" }, new[] { userId.ToString(), "!all" }, internalHandler);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToUserLiquidationUpdatesAsync(long userId, string settlementAsset, Action<DataEvent<GateIoPerpLiquidation[]>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpLiquidation[]>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpLiquidation[]>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoAuthSubscription<GateIoPerpLiquidation[]>(_logger, this, "futures.liquidates", new[] { "futures.liquidates" }, new[] { userId.ToString(), "!all" }, internalHandler);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToUserAutoDeleverageUpdatesAsync(long userId, string settlementAsset, Action<DataEvent<GateIoPerpAutoDeleverage[]>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpAutoDeleverage[]>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpAutoDeleverage[]>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoAuthSubscription<GateIoPerpAutoDeleverage[]>(_logger, this, "futures.auto_deleverages", new[] { "futures.auto_deleverages" }, new[] { userId.ToString(), "!all" }, internalHandler);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToPositionCloseUpdatesAsync(long userId, string settlementAsset, Action<DataEvent<GateIoPerpPositionCloseUpdate[]>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpPositionCloseUpdate[]>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpPositionCloseUpdate[]>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoAuthSubscription<GateIoPerpPositionCloseUpdate[]>(_logger, this, "futures.position_closes", new[] { "futures.position_closes" }, new[] { userId.ToString(), "!all" }, internalHandler);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToBalanceUpdatesAsync(long userId, string settlementAsset, Action<DataEvent<GateIoPerpBalanceUpdate[]>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpBalanceUpdate[]>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpBalanceUpdate[]>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoAuthSubscription<GateIoPerpBalanceUpdate[]>(_logger, this, "futures.balances", new[] { "futures.balances" }, new[] { userId.ToString() }, internalHandler);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToReduceRiskLimitUpdatesAsync(long userId, string settlementAsset, Action<DataEvent<GateIoPerpRiskLimitUpdate[]>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpRiskLimitUpdate[]>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpRiskLimitUpdate[]>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoAuthSubscription<GateIoPerpRiskLimitUpdate[]>(_logger, this, "futures.reduce_risk_limits", new[] { "futures.reduce_risk_limits" }, new[] { userId.ToString(), "!all" }, internalHandler);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToPositionUpdatesAsync(long userId, string settlementAsset, Action<DataEvent<GateIoPositionUpdate[]>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPositionUpdate[]>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPositionUpdate[]>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoAuthSubscription<GateIoPositionUpdate[]>(_logger, this, "futures.positions", new[] { "futures.positions" }, new[] { userId.ToString(), "!all" }, internalHandler);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToTriggerOrderUpdatesAsync(long userId, string settlementAsset, Action<DataEvent<GateIoPerpTriggerOrderUpdate[]>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoPerpTriggerOrderUpdate[]>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoPerpTriggerOrderUpdate[]>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoAuthSubscription<GateIoPerpTriggerOrderUpdate[]>(_logger, this, "futures.autoorders", new[] { "futures.autoorders" }, new[] { userId.ToString(), "!all" }, internalHandler);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToAdlUpdatesAsync(string settlementAsset, Action<DataEvent<GateIoAdlUpdate[]>> onMessage, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, GateIoSocketMessage<GateIoAdlUpdate[]>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Timestamp);

                onMessage(
                    new DataEvent<GateIoAdlUpdate[]>(GateIoExchange.ExchangeName, data.Result, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Timestamp, GetTimeOffset())
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new GateIoAuthSubscription<GateIoAdlUpdate[]>(_logger, this, "futures.position_adl_rank", new[] { "futures.position_adl_rank" }, new[] { "!all" }, internalHandler);
            return await SubscribeAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<QueryResult<GateIoPerpOrder>> PlaceOrderAsync(
            string settlementAsset,
            string contract,
            OrderSide orderSide,
            int quantity,
            decimal? price = null,
            bool? closePosition = null,
            bool? reduceOnly = null,
            TimeInForce? timeInForce = null,
            int? icebergQuantity = null,
            CloseSide? closeSide = null,
            SelfTradePreventionMode? stpMode = null,
            string? text = null,
            CancellationToken ct = default)
        {
            var id = ExchangeHelpers.NextId();
            var query = new GateIoRequestQuery<GateIoFuturesPlaceOrderRequest, GateIoPerpOrder>(this, id, "futures.order_place", "api", new GateIoFuturesPlaceOrderRequest
            {
                Close = closePosition,
                CloseSide = closeSide,
                Contract = contract,
                Iceberg = icebergQuantity,
                Price = price,
                Quantity = orderSide == OrderSide.Buy ? quantity : -quantity,
                ReduceOnly = reduceOnly,
                StpMode = stpMode,
                Text = text,
                TimeInForce = timeInForce
            }, true,
            new Dictionary<string, string>
            {
                { "X-Gate-Channel-Id", LibraryHelpers.GetClientReference(() => ClientOptions.BrokerId, Exchange)  }
            });

            return await QueryAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), query, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<QueryResult<GateIoPerpOrder[]>> PlaceMultipleOrderAsync(
            string settlementAsset,
            IEnumerable<GateIoPerpBatchPlaceRequest> orders,
            CancellationToken ct = default)
        {
            var id = ExchangeHelpers.NextId();
            var query = new GateIoRequestQuery<GateIoFuturesPlaceOrderRequest[], GateIoPerpOrder[]>(this, id, "futures.order_batch_place", "api", orders.Select(o => new GateIoFuturesPlaceOrderRequest
            {
                Close = o.ClosePosition,
                CloseSide = o.CloseSide,
                Contract = o.Contract,
                Iceberg = o.IcebergQuantity,
                Price = o.Price,
                Quantity = o.Quantity,
                ReduceOnly = o.ReduceOnly,
                StpMode = o.StpMode,
                Text = o.Text,
                TimeInForce = o.TimeInForce
            }).ToArray(), true,
            new Dictionary<string, string>
            {
                { "X-Gate-Channel-Id", LibraryHelpers.GetClientReference(() => ClientOptions.BrokerId, Exchange) }
            });

            return await QueryAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), query, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<QueryResult<GateIoPerpOrder>> GetOrderAsync(string settlementAsset, long orderId, CancellationToken ct = default)
        {
            var id = ExchangeHelpers.NextId();
            var query = new GateIoRequestQuery<GateIoFuturesGetOrderRequest, GateIoPerpOrder>(this, id, "futures.order_status", "api", new GateIoFuturesGetOrderRequest
            {
                OrderId = orderId.ToString()
            }, true);

            return await QueryAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), query, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<QueryResult<GateIoPerpOrder[]>> GetOrdersAsync(
            string settlementAsset,
            bool open,
            string? contract = null,
            int? limit = null,
            int? offset = null,
            string? lastId = null,
            CancellationToken ct = default)
        {
            var id = ExchangeHelpers.NextId();
            var query = new GateIoRequestQuery<GateIoFuturesListOrdersRequest, GateIoPerpOrder[]>(this, id, "futures.order_list", "api", new GateIoFuturesListOrdersRequest
            {
                Contract = contract,
                LastId = lastId,
                Limit = limit,
                Offset = offset,
                Status = open ? "open" : "close"
            }, true);

            return await QueryAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), query, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<QueryResult<GateIoPerpOrder>> CancelOrderAsync(string settlementAsset, long orderId, CancellationToken ct = default)
        {
            var id = ExchangeHelpers.NextId();
            var query = new GateIoRequestQuery<GateIoFuturesGetOrderRequest, GateIoPerpOrder>(this, id, "futures.order_cancel", "api", new GateIoFuturesGetOrderRequest
            {
                OrderId = orderId.ToString()
            }, true);

            return await QueryAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), query, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<QueryResult<GateIoPerpOrder[]>> CancelOrdersAsync(
            string settlementAsset,
            string contract,
            OrderSide? side = null,
            CancellationToken ct = default)
        {
            var id = ExchangeHelpers.NextId();
            var query = new GateIoRequestQuery<GateIoFuturesCancelAllOrderRequest, GateIoPerpOrder[]>(this, id, "futures.order_cancel_cp", "api", new GateIoFuturesCancelAllOrderRequest
            {
                Contract = contract,
                Side = side == null ? null : side == OrderSide.Buy ? "bid" : "ask"
            }, true);

            return await QueryAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), query, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<QueryResult<GateIoOrder>> EditOrderAsync(string settlementAsset,
            long orderId,
            decimal? price = null,
            int? quantity = null,
            string? amendText = null,
            CancellationToken ct = default)
        {
            var id = ExchangeHelpers.NextId();
            var query = new GateIoRequestQuery<GateIoFuturesAmendOrderRequest, GateIoOrder>(this, id, "futures.order_amend", "api", new GateIoFuturesAmendOrderRequest
            {
                Quantity = quantity,
                Price = price,
                AmendText = amendText,
                OrderId = orderId.ToString()
            }, true);

            return await QueryAsync(BaseAddress.AppendPath(GetSocketPath(settlementAsset)), query, ct).ConfigureAwait(false);
        }

        private string GetSocketPath(string settlementAsset) => $"{(!_demoTrading ? "v4/ws" : "v4/ws/futures")}/{settlementAsset.ToLowerInvariant()}";

        /// <inheritdoc />
        public override string FormatSymbol(string baseAsset, string quoteAsset, TradingMode tradingMode, DateTime? deliverTime = null)
                => GateIoExchange.FormatSymbol(baseAsset, quoteAsset, tradingMode, deliverTime);
    }
}
