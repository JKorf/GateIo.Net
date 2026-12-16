using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.Objects;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using GateIo.Net.Interfaces.Clients.SpotApi;
using GateIo.Net.Objects.Options;
using CryptoExchange.Net.Clients;
using CryptoExchange.Net.Interfaces;
using CryptoExchange.Net.Converters.MessageParsing;
using CryptoExchange.Net.Converters.SystemTextJson;
using System.Linq;
using CryptoExchange.Net.SharedApis;
using CryptoExchange.Net.Objects.Errors;
using System.Net.Http.Headers;
using CryptoExchange.Net.Converters.MessageParsing.DynamicConverters;
using GateIo.Net.Clients.MessageHandlers;

namespace GateIo.Net.Clients.SpotApi
{
    /// <inheritdoc cref="IGateIoRestClientSpotApi" />
    internal partial class GateIoRestClientSpotApi : RestApiClient<GateIoEnvironment, GateIoAuthenticationProvider, GateIoCredentials>, IGateIoRestClientSpotApi
    {
        #region fields 
        private readonly Lazy<GateIoRestClientSpotSharedApi> _sharedApi;

        protected override IRestMessageHandler MessageHandler { get; } = new GateIoRestMessageHandler(GateIoErrors.RestErrors);
        internal new GateIoRestOptions ClientOptions => (GateIoRestOptions)base.ClientOptions;
        protected override ErrorMapping ErrorMapping => GateIoErrors.RestErrors;
        #endregion

        #region Api clients
        /// <inheritdoc />
        public IGateIoRestClientSpotApiAccount Account { get; }
        /// <inheritdoc />
        public IGateIoRestClientSpotApiExchangeData ExchangeData { get; }
        /// <inheritdoc />
        public IGateIoRestClientSpotApiTrading Trading { get; }
        /// <inheritdoc />
        public string ExchangeName => "GateIo";
        #endregion

        #region constructor/destructor
        internal GateIoRestClientSpotApi(ILoggerFactory? loggerFactory, HttpClient? httpClient, GateIoRestOptions options)
            : base(loggerFactory, GateIoExchange.Metadata.Id, httpClient, options.Environment.RestClientAddress, options, options.SpotOptions)
        {
            Account = new GateIoRestClientSpotApiAccount(this);
            ExchangeData = new GateIoRestClientSpotApiExchangeData(_logger, this);
            Trading = new GateIoRestClientSpotApiTrading(_logger, this);

            _sharedApi = new(() => new GateIoRestClientSpotSharedApi(this));

            ParameterPositions[HttpMethod.Delete] = HttpMethodParameterPosition.InUri;
        }
        #endregion

        /// <inheritdoc />
        protected override IMessageSerializer CreateSerializer() => new SystemTextJsonMessageSerializer(SerializerOptions.WithConverters(GateIoExchange._serializerContext));

        /// <inheritdoc />
        protected override GateIoAuthenticationProvider CreateAuthenticationProvider(GateIoCredentials credentials)
            => new GateIoAuthenticationProvider(credentials);

        internal async Task<HttpResult> SendAsync(RequestDefinition definition, Parameters? parameters, CancellationToken cancellationToken, int? weight = null)
            => await base.SendAsync<Unit>(definition, parameters, cancellationToken, null, weight).ConfigureAwait(false);

        internal async Task<HttpResult<T>> SendAsync<T>(RequestDefinition definition, Parameters? parameters, CancellationToken cancellationToken, int? weight = null, Dictionary<string, string>? requestHeaders = null, string? rateLimitKeySuffix = null) where T : class
        {
            var result = await base.SendAsync<T>(definition, parameters, cancellationToken, requestHeaders, weight, rateLimitKeySuffix: rateLimitKeySuffix).ConfigureAwait(false);
            return result;
        }

        internal async Task<HttpResult<T>> SendAsync<T>(RequestDefinition definition, Parameters? queryParameters, Parameters? bodyParameters, CancellationToken cancellationToken, int? weight = null, string? rateLimitKeySuffix = null) where T : class
        {
            var result = await base.SendAsync<T>(definition, queryParameters, bodyParameters, cancellationToken, null, weight, rateLimitKeySuffix: rateLimitKeySuffix).ConfigureAwait(false);
            return result;
        }

        /// <inheritdoc />
        protected override Task<HttpResult<DateTime>> GetServerTimestampAsync()
            => ExchangeData.GetServerTimeAsync();

        /// <inheritdoc />
        public override string FormatSymbol(string baseAsset, string quoteAsset, TradingMode tradingMode, DateTime? deliverTime = null)
                => GateIoExchange.FormatSymbol(baseAsset, quoteAsset, tradingMode, deliverTime);

        public IGateIoRestClientSpotApiShared SharedClient => _sharedApi.Value;
        public IGateIoRestClientSpotSharedApi SharedApi => _sharedApi.Value;
    }
}
