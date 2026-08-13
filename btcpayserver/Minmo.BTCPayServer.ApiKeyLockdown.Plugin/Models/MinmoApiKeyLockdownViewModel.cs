using System.Collections.Generic;

namespace Minmo.BTCPayServer.ApiKeyLockdown.Plugin.Models;

public sealed class MinmoApiKeyLockdownViewModel
{
    public bool Enabled { get; set; } = true;
    public bool AllowServerAdmins { get; set; } = true;
    public HashSet<string> AllowedRoleIds { get; set; } = new();
    public List<RoleOption> Roles { get; set; } = new();

    public sealed class RoleOption
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsServerRole { get; set; }
    }
}
