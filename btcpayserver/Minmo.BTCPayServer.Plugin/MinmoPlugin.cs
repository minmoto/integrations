using BTCPayServer.Abstractions.Models;
using BTCPayServer;
using BTCPayServer.Lightning;
using Microsoft.Extensions.DependencyInjection;

namespace Minmo.BTCPayServer.Plugin;

public sealed class MinmoPlugin : BaseBTCPayServerPlugin
{
    public override string Identifier { get; } = "Minmo.BTCPayServer.Plugin";
    public override string Name { get; } = "Minmo";
    public override string Description { get; } =
        "Adds a receive-only Minmo wallet Lightning connection string for BTCPay Server.";

    public override void Execute(IServiceCollection applicationBuilder)
    {
        applicationBuilder.AddSingleton<Func<HttpClient, ILightningConnectionStringHandler>>(
            httpClient => new MinmoLightningConnectionStringHandler(httpClient));
        applicationBuilder.AddUIExtension(
            "ln-payment-method-setup-custom",
            "/Plugins/Minmo.BTCPayServer.Plugin/Views/MinmoLightningNodeHelp.cshtml");
    }
}
