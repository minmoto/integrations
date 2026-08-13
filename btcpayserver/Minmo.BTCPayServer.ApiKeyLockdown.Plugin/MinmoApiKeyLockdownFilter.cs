using System;
using System.Threading.Tasks;
using BTCPayServer.Abstractions.Extensions;
using BTCPayServer.Abstractions.Models;
using BTCPayServer.Controllers;
using BTCPayServer.Controllers.Greenfield;
using BTCPayServer.Plugins.Bitpay.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Minmo.BTCPayServer.ApiKeyLockdown.Plugin;

public sealed class MinmoApiKeyLockdownFilter : IAsyncActionFilter
{
    private const string LockdownMessage =
        "API key and access token management is disabled for your role on this BTCPay Server instance.";

    private readonly MinmoApiKeyLockdownPolicy _policy;

    public MinmoApiKeyLockdownFilter(MinmoApiKeyLockdownPolicy policy)
    {
        _policy = policy;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (ShouldCheckPolicy(context) &&
            !await _policy.CanAccessApiKeyAndTokenExperiences(context.HttpContext.User))
        {
            context.Result = CreateBlockedResult(context);
            return;
        }

        await next();
    }

    private static bool ShouldCheckPolicy(ActionExecutingContext context)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor action)
        {
            return false;
        }

        if (action.ControllerTypeInfo.AsType() == typeof(GreenfieldApiKeysController) &&
            context.HttpContext.Request.Method.Equals(HttpMethods.Post, StringComparison.OrdinalIgnoreCase) &&
            (action.ActionName == nameof(GreenfieldApiKeysController.CreateAPIKey) ||
             action.ActionName == nameof(GreenfieldApiKeysController.CreateUserAPIKey)))
        {
            return true;
        }

        if (action.ControllerTypeInfo.AsType() == typeof(UIManageController) &&
            (action.ActionName == nameof(UIManageController.APIKeys) ||
             action.ActionName == nameof(UIManageController.AddApiKey) ||
             action.ActionName == nameof(UIManageController.AuthorizeAPIKey)))
        {
            return true;
        }

        return action.ControllerTypeInfo.AsType() == typeof(UIStoresTokenController);
    }

    private static IActionResult CreateBlockedResult(ActionExecutingContext context)
    {
        if (IsApiRequest(context.HttpContext.Request))
        {
            return new ObjectResult(new
            {
                code = "api-key-and-access-token-management-disabled",
                message = LockdownMessage
            })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }

        if (context.Controller is Controller controller)
        {
            controller.TempData.SetStatusMessageModel(new StatusMessageModel
            {
                Severity = StatusMessageModel.StatusSeverity.Error,
                Message = LockdownMessage
            });
        }

        return new ViewResult
        {
            StatusCode = StatusCodes.Status403Forbidden,
            ViewName = IsStoreAccessTokensRequest(context)
                ? $"{MinmoApiKeyLockdownPlugin.ViewBasePath}/AccessTokensLocked.cshtml"
                : $"{MinmoApiKeyLockdownPlugin.ViewBasePath}/ApiKeysLocked.cshtml"
        };
    }

    private static bool IsStoreAccessTokensRequest(ActionExecutingContext context)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor action)
        {
            return false;
        }

        return action.ControllerTypeInfo.AsType() == typeof(UIStoresTokenController);
    }

    private static bool IsApiRequest(HttpRequest request)
    {
        return request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) ||
               request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
    }
}
