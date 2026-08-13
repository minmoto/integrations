using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using BTCPayServer;
using BTCPayServer.Abstractions.Extensions;
using BTCPayServer.Services;
using BTCPayServer.Services.Stores;

namespace Minmo.BTCPayServer.ApiKeyLockdown.Plugin;

public sealed class MinmoApiKeyLockdownPolicy
{
    private readonly SettingsRepository _settingsRepository;
    private readonly StoreRepository _storeRepository;

    public MinmoApiKeyLockdownPolicy(SettingsRepository settingsRepository, StoreRepository storeRepository)
    {
        _settingsRepository = settingsRepository;
        _storeRepository = storeRepository;
    }

    public async Task<MinmoApiKeyLockdownSettings> GetSettings()
    {
        return await _settingsRepository.GetSettingAsync<MinmoApiKeyLockdownSettings>() ??
               new MinmoApiKeyLockdownSettings();
    }

    public async Task UpdateSettings(MinmoApiKeyLockdownSettings settings)
    {
        settings.AllowedRoleIds = settings.AllowedRoleIds
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(role => role, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        await _settingsRepository.UpdateSetting(settings);
    }

    public async Task<bool> CanAccessApiKeyAndTokenExperiences(ClaimsPrincipal user)
    {
        var settings = await GetSettings();
        if (!settings.Enabled)
        {
            return true;
        }

        if (settings.AllowServerAdmins && user.IsInRole(Roles.ServerAdmin))
        {
            return true;
        }

        var allowedRoleIds = settings.AllowedRoleIds;
        if (allowedRoleIds.Length == 0)
        {
            return false;
        }

        var userId = user.GetIdOrNull();
        if (string.IsNullOrEmpty(userId))
        {
            return false;
        }

        var stores = await _storeRepository.GetStoresByUserId(userId);
        return stores
            .SelectMany(store => store.UserStores)
            .Where(userStore => userStore.ApplicationUserId == userId)
            .Any(userStore => allowedRoleIds.Contains(userStore.StoreRoleId, StringComparer.OrdinalIgnoreCase));
    }
}
