using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Net.Http.Headers;
using BTCPayServer.Lightning;
using BTCPayServer.Payments.Lightning;
using NBitcoin;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Minmo.BTCPayServer.Plugin;

internal sealed class MinmoLightningClient : IExtendedLightningClient
{
    private static readonly JsonSerializer Serializer = JsonSerializer.Create(new JsonSerializerSettings
    {
        DateParseHandling = DateParseHandling.DateTimeOffset
    });

    private readonly HttpClient _httpClient;
    private readonly MinmoLightningConnectionString _connection;
    private readonly Network _network;

    public MinmoLightningClient(
        HttpClient httpClient,
        MinmoLightningConnectionString connection,
        Network network)
    {
        _httpClient = httpClient;
        _connection = connection;
        _network = network;
    }

    public string? DisplayName => "Minmo";
    public Uri? ServerUri => _connection.Server;

    public override string ToString()
    {
        return $"type=minmo;server={_connection.Server};team-id={_connection.TeamId};wallet-id={_connection.WalletId};api-token=***";
    }

    public async Task<ValidationResult?> Validate()
    {
        try
        {
            await GetInfo(CancellationToken.None);
            return ValidationResult.Success;
        }
        catch (Exception ex)
        {
            return new ValidationResult($"Minmo wallet connection failed: {ex.Message}");
        }
    }

    public async Task<LightningNodeInformation> GetInfo(CancellationToken cancellation = default)
    {
        var json = await SendJson(HttpMethod.Get, "info", null, cancellation);
        var info = new LightningNodeInformation
        {
            Alias = json.Value<string>("alias") ?? "Minmo",
            Color = json.Value<string>("color") ?? "#0f766e",
            Version = "Minmo",
            BlockHeight = json.Value<int?>("blockHeight") ?? 0
        };
        info.NodeInfoList.AddRange(ParseNodeInfoList(json));
        return info;
    }

    public async Task<LightningNodeBalance> GetBalance(CancellationToken cancellation = default)
    {
        var json = await SendJson(HttpMethod.Get, "balance", null, cancellation);
        var offchain = json["offchain"] as JObject;
        return new LightningNodeBalance
        {
            OffchainBalance = new OffchainBalance
            {
                Local = ParseLightMoney(offchain?["local"]),
                Remote = ParseLightMoney(offchain?["remote"]),
                Opening = ParseLightMoney(offchain?["unsettled"]),
                Closing = LightMoney.Zero
            }
        };
    }

    public async Task<LightningInvoice> CreateInvoice(
        CreateInvoiceParams invoice,
        CancellationToken cancellation = default)
    {
        var payload = new JObject
        {
            ["amountSats"] = invoice.Amount
                .ToUnit(LightMoneyUnit.Satoshi)
                .ToString("0", CultureInfo.InvariantCulture),
            ["description"] = invoice.Description ?? string.Empty,
            ["expiry"] = Math.Max(1, (int)invoice.Expiry.TotalSeconds)
        };
        var json = await SendJson(HttpMethod.Post, "invoices", payload, cancellation);
        return ToLightningInvoice(json);
    }

    public Task<LightningInvoice> CreateInvoice(
        LightMoney amount,
        string description,
        TimeSpan expiry,
        CancellationToken cancellation = default)
    {
        return CreateInvoice(new CreateInvoiceParams(amount, description, expiry), cancellation);
    }

    public async Task<LightningInvoice?> GetInvoice(
        string invoiceId,
        CancellationToken cancellation = default)
    {
        var json = await SendJson(
            HttpMethod.Get,
            $"invoices/{Uri.EscapeDataString(invoiceId)}",
            null,
            cancellation);
        return ToLightningInvoice(json);
    }

    public Task<LightningInvoice?> GetInvoice(uint256 invoiceId, CancellationToken cancellation = default)
    {
        return GetInvoice(invoiceId.ToString(), cancellation);
    }

    public async Task<LightningPayment?> GetPayment(
        string paymentHash,
        CancellationToken cancellation = default)
    {
        var json = await SendJson(
            HttpMethod.Get,
            $"payments/{Uri.EscapeDataString(paymentHash)}",
            null,
            cancellation);
        return new LightningPayment
        {
            Id = json.Value<string>("id") ?? paymentHash,
            PaymentHash = json.Value<string>("paymentHash") ?? paymentHash,
            Status = ParsePaymentStatus(json.Value<string>("status")),
            BOLT11 = json.Value<string>("BOLT11"),
            Amount = ParseLightMoney(json["amount"]),
            AmountSent = ParseLightMoney(json["amount"]),
            Fee = ParseLightMoney(json["fee"]),
            CreatedAt = json.Value<DateTimeOffset?>("createdAt")
        };
    }

    public Task<PayResponse> Pay(PayInvoiceParams payParams, CancellationToken cancellation = default)
    {
        throw new NotSupportedException("Minmo BTCPay connections are receive-only.");
    }

    public Task<PayResponse> Pay(string bolt11, CancellationToken cancellation = default)
    {
        throw new NotSupportedException("Minmo BTCPay connections are receive-only.");
    }

    public Task<PayResponse> Pay(
        string bolt11,
        PayInvoiceParams? payParams,
        CancellationToken cancellation = default)
    {
        throw new NotSupportedException("Minmo BTCPay connections are receive-only.");
    }

    public Task<LightningInvoice[]> ListInvoices(CancellationToken cancellation = default)
    {
        return Task.FromResult(Array.Empty<LightningInvoice>());
    }

    public Task<LightningInvoice[]> ListInvoices(
        ListInvoicesParams request,
        CancellationToken cancellation = default)
    {
        return Task.FromResult(Array.Empty<LightningInvoice>());
    }

    public Task<LightningPayment[]> ListPayments(CancellationToken cancellation = default)
    {
        return Task.FromResult(Array.Empty<LightningPayment>());
    }

    public Task<LightningPayment[]> ListPayments(
        ListPaymentsParams request,
        CancellationToken cancellation = default)
    {
        return Task.FromResult(Array.Empty<LightningPayment>());
    }

    public Task CancelInvoice(string invoiceId, CancellationToken cancellation = default)
    {
        throw new NotSupportedException("Minmo does not expose invoice cancellation.");
    }

    public Task<ILightningInvoiceListener> Listen(CancellationToken cancellation = default)
    {
        return Task.FromResult<ILightningInvoiceListener>(new MinmoLightningInvoiceListener());
    }

    public Task<ConnectionResult> ConnectTo(NodeInfo nodeInfo, CancellationToken cancellation = default)
    {
        throw new NotSupportedException("Minmo does not expose peer management.");
    }

    public Task<LightningChannel[]> ListChannels(CancellationToken cancellation = default)
    {
        return Task.FromResult(Array.Empty<LightningChannel>());
    }

    public Task<OpenChannelResponse> OpenChannel(OpenChannelRequest openChannelRequest, CancellationToken cancellation = default)
    {
        throw new NotSupportedException("Minmo does not expose channel management.");
    }

    public Task<BitcoinAddress> GetDepositAddress(CancellationToken cancellation = default)
    {
        throw new NotSupportedException("Minmo BTCPay plugin currently exposes Lightning receive only.");
    }

    private async Task<JObject> SendJson(
        HttpMethod method,
        string operation,
        JObject? payload,
        CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(method, _connection.BuildUri(
            $"/v1/btcpay/teams/{Uri.EscapeDataString(_connection.TeamId)}/wallets/{Uri.EscapeDataString(_connection.WalletId)}/{operation}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _connection.ApiToken);
        if (payload is not null)
        {
            request.Content = new StringContent(payload.ToString(Formatting.None));
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        }

        using var response = await _httpClient.SendAsync(request, cancellation);
        var responseBody = await response.Content.ReadAsStringAsync(cancellation);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Minmo wallet request failed with {(int)response.StatusCode}: {responseBody}");
        }

        return JObject.Parse(responseBody);
    }

    private LightningInvoice ToLightningInvoice(JObject json)
    {
        return new LightningInvoice
        {
            Id = json.Value<string>("id"),
            Status = ParseInvoiceStatus(json.Value<string>("status")),
            BOLT11 = json.Value<string>("BOLT11"),
            PaymentHash = json.Value<string>("paymentHash"),
            ExpiresAt = json.Value<DateTimeOffset?>("expiresAt") ?? DateTimeOffset.UtcNow.AddMinutes(5),
            Amount = ParseLightMoney(json["amount"]),
            AmountReceived = ParseLightMoney(json["amountReceived"])
        };
    }

    private static NodeInfo[] ParseNodeInfoList(JObject json)
    {
        var nodeUris = json["nodeURIs"] as JArray;
        if (nodeUris is null)
        {
            return Array.Empty<NodeInfo>();
        }

        return nodeUris
            .Select(token => token.Type == JTokenType.String && NodeInfo.TryParse(token.Value<string>(), out var nodeInfo)
                ? nodeInfo
                : null)
            .Where(nodeInfo => nodeInfo is not null)
            .Cast<NodeInfo>()
            .ToArray();
    }

    private static LightningInvoiceStatus ParseInvoiceStatus(string? status)
    {
        return status?.ToLowerInvariant() switch
        {
            "paid" or "complete" or "completed" or "settled" => LightningInvoiceStatus.Paid,
            "expired" => LightningInvoiceStatus.Expired,
            _ => LightningInvoiceStatus.Unpaid
        };
    }

    private static LightningPaymentStatus ParsePaymentStatus(string? status)
    {
        return status?.ToLowerInvariant() switch
        {
            "paid" or "complete" or "completed" or "settled" => LightningPaymentStatus.Complete,
            "failed" => LightningPaymentStatus.Failed,
            "pending" => LightningPaymentStatus.Pending,
            _ => LightningPaymentStatus.Unknown
        };
    }

    private static LightMoney ParseLightMoney(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null)
        {
            return LightMoney.Zero;
        }

        if (token.Type == JTokenType.Integer || token.Type == JTokenType.Float)
        {
            return LightMoney.FromUnit(token.Value<decimal>(), LightMoneyUnit.Satoshi);
        }

        var value = token.Value<string>();
        if (string.IsNullOrWhiteSpace(value))
        {
            return LightMoney.Zero;
        }

        if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var sats))
        {
            return LightMoney.FromUnit(sats, LightMoneyUnit.Satoshi);
        }

        using var reader = token.CreateReader();
        return Serializer.Deserialize<LightMoney>(reader) ?? LightMoney.Zero;
    }
}

internal sealed class MinmoLightningInvoiceListener : ILightningInvoiceListener
{
    public void Dispose()
    {
    }

    public async Task<LightningInvoice> WaitInvoice(CancellationToken cancellation = default)
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellation);
        throw new OperationCanceledException(cancellation);
    }
}
