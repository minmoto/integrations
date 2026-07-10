namespace Minmo.BTCPayServer.Plugin;

internal sealed record MinmoLightningConnectionString(
    Uri Server,
    string TeamId,
    string WalletId,
    string ApiToken)
{
    public const string Type = "minmo";

    public static MinmoLightningConnectionString Parse(string connectionString)
    {
        var values = ParseValues(connectionString);
        if (!values.TryGetValue("type", out var type) ||
            !string.Equals(type, Type, StringComparison.OrdinalIgnoreCase))
        {
            throw new FormatException("Minmo connection strings must start with type=minmo.");
        }

        var server = Required(values, "server");
        if (!Uri.TryCreate(server, UriKind.Absolute, out var serverUri) ||
            serverUri.Scheme is not ("http" or "https"))
        {
            throw new FormatException("Minmo connection string server must be an absolute HTTP or HTTPS URL.");
        }

        return new MinmoLightningConnectionString(
            TrimServer(serverUri),
            Required(values, "team-id"),
            Required(values, "wallet-id"),
            Required(values, "api-token"));
    }

    private static Uri TrimServer(Uri server)
    {
        var builder = new UriBuilder(server)
        {
            Path = server.AbsolutePath.TrimEnd('/'),
            Query = string.Empty,
            Fragment = string.Empty
        };
        return builder.Uri;
    }

    private static string Required(IReadOnlyDictionary<string, string> values, string key)
    {
        if (!values.TryGetValue(key, out var value) || string.IsNullOrWhiteSpace(value))
        {
            throw new FormatException($"Minmo connection string is missing {key}.");
        }
        return value;
    }

    private static Dictionary<string, string> ParseValues(string connectionString)
    {
        return connectionString
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => part.Split('=', 2))
            .Where(parts => parts.Length == 2 && !string.IsNullOrWhiteSpace(parts[0]))
            .ToDictionary(
                parts => parts[0].Trim().ToLowerInvariant(),
                parts => Uri.UnescapeDataString(parts[1].Trim()),
                StringComparer.OrdinalIgnoreCase);
    }

    public Uri BuildUri(string path)
    {
        var relativePath = path.StartsWith('/') ? path[1..] : path;
        var baseUri = Server.AbsoluteUri.EndsWith('/')
            ? Server
            : new Uri(Server.AbsoluteUri + "/");
        return new Uri(baseUri, relativePath);
    }
}
