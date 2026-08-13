namespace Minmo.BTCPayServer.ApiKeyLockdown.Plugin;

public sealed class MinmoApiKeyLockdownSettings
{
    public bool Enabled { get; set; } = true;
    public bool AllowServerAdmins { get; set; } = true;
    public string[] AllowedRoleIds { get; set; } = [];
}
