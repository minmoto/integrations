using BTCPayServer.Abstractions.Models;
using BTCPayServer;
using Microsoft.Extensions.DependencyInjection;

namespace Minmo.BTCPayServer.ApiKeyLockdown.Plugin;

public sealed class MinmoApiKeyLockdownPlugin : BaseBTCPayServerPlugin
{
    public const string Area = "MinmoApiKeyLockdown";
    public const string ViewBasePath = $"/Plugins/{Area}/Views";

    public override string Identifier { get; } = "Minmo.BTCPayServer.ApiKeyLockdown.Plugin";
    public override string Name { get; } = "API Key Lockdown";
    public override string Description { get; } =
        "Restricts account API keys and store access token management by role.";
    public string Documentation { get; } =
        "https://github.com/minmoto/integrations/tree/main/btcpayserver/Minmo.BTCPayServer.ApiKeyLockdown.Plugin#readme";
    public string Source { get; } =
        "https://github.com/minmoto/integrations/tree/main/btcpayserver/Minmo.BTCPayServer.ApiKeyLockdown.Plugin";
    public string Author { get; } = "minmoto";
    public string AuthorLink { get; } = "https://github.com/minmoto";

    public override void Execute(IServiceCollection services)
    {
        services.AddUIExtension("server-nav", $"{ViewBasePath}/NavExtension.cshtml");
        services.AddSettingsAccessor<MinmoApiKeyLockdownSettings>();
        services.AddSingleton<MinmoApiKeyLockdownPolicy>();

        services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(options =>
        {
            options.Filters.Add<MinmoApiKeyLockdownFilter>();
        });
    }
}
