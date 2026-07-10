using BTCPayServer.Lightning;
using NBitcoin;

namespace Minmo.BTCPayServer.Plugin;

internal sealed class MinmoLightningConnectionStringHandler : ILightningConnectionStringHandler
{
    private readonly HttpClient _httpClient;

    public MinmoLightningConnectionStringHandler(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public ILightningClient? Create(string connectionString, Network network, out string? error)
    {
        error = null;
        var values = connectionString
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => part.Split('=', 2))
            .Where(parts => parts.Length == 2)
            .ToDictionary(parts => parts[0].Trim(), parts => parts[1].Trim(), StringComparer.OrdinalIgnoreCase);

        if (!values.TryGetValue("type", out var type) ||
            !string.Equals(type, MinmoLightningConnectionString.Type, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            return new MinmoLightningClient(
                _httpClient,
                MinmoLightningConnectionString.Parse(connectionString),
                network);
        }
        catch (FormatException ex)
        {
            error = ex.Message;
            return null;
        }
    }
}
