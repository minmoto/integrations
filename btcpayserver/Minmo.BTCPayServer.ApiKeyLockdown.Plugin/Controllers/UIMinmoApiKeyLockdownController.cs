using System.Linq;
using System.Threading.Tasks;
using BTCPayServer;
using BTCPayServer.Abstractions.Constants;
using BTCPayServer.Abstractions.Extensions;
using BTCPayServer.Abstractions.Models;
using BTCPayServer.Client;
using BTCPayServer.Services.Stores;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AuthenticationSchemes = BTCPayServer.Abstractions.Constants.AuthenticationSchemes;

namespace Minmo.BTCPayServer.ApiKeyLockdown.Plugin.Controllers;

[Area(MinmoApiKeyLockdownPlugin.Area)]
[Authorize(Policy = Policies.CanModifyServerSettings, AuthenticationSchemes = AuthenticationSchemes.Cookie)]
public sealed class UIMinmoApiKeyLockdownController : Controller
{
    private readonly MinmoApiKeyLockdownPolicy _policy;
    private readonly StoreRepository _storeRepository;

    public UIMinmoApiKeyLockdownController(
        MinmoApiKeyLockdownPolicy policy,
        StoreRepository storeRepository)
    {
        _policy = policy;
        _storeRepository = storeRepository;
    }

    [HttpGet("~/server/services/minmo-api-key-lockdown")]
    public async Task<IActionResult> Configure()
    {
        return View(await CreateViewModel(await _policy.GetSettings()));
    }

    [HttpPost("~/server/services/minmo-api-key-lockdown")]
    public async Task<IActionResult> Configure(Models.MinmoApiKeyLockdownViewModel viewModel)
    {
        if (!ModelState.IsValid)
        {
            return View(await CreateViewModel(new MinmoApiKeyLockdownSettings
            {
                Enabled = viewModel.Enabled,
                AllowServerAdmins = viewModel.AllowServerAdmins,
                AllowedRoleIds = viewModel.AllowedRoleIds.ToArray()
            }));
        }

        await _policy.UpdateSettings(new MinmoApiKeyLockdownSettings
        {
            Enabled = viewModel.Enabled,
            AllowServerAdmins = viewModel.AllowServerAdmins,
            AllowedRoleIds = viewModel.AllowedRoleIds.ToArray()
        });

        TempData.SetStatusMessageModel(new StatusMessageModel
        {
            Severity = StatusMessageModel.StatusSeverity.Success,
            Message = "Greenfield API key policy saved"
        });

        return RedirectToAction(nameof(Configure));
    }

    private async Task<Models.MinmoApiKeyLockdownViewModel> CreateViewModel(MinmoApiKeyLockdownSettings settings)
    {
        var roles = await _storeRepository.GetStoreRoles(null);
        return new Models.MinmoApiKeyLockdownViewModel
        {
            Enabled = settings.Enabled,
            AllowServerAdmins = settings.AllowServerAdmins,
            AllowedRoleIds = settings.AllowedRoleIds.ToHashSet(System.StringComparer.OrdinalIgnoreCase),
            Roles = roles
                .Select(role => new Models.MinmoApiKeyLockdownViewModel.RoleOption
                {
                    Id = role.Id,
                    Name = role.Role,
                    IsServerRole = role.IsServerRole
                })
                .ToList()
        };
    }
}
