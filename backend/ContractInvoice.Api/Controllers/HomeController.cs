using Microsoft.AspNetCore.Mvc;
using ContractInvoice.Api.Services;
using Microsoft.AspNetCore.Authorization;


public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    [Authorize]
    public async Task<IActionResult> TestPermission(
        [FromServices] IPermissionService permissionService)
    {
        var hasPermission = await permissionService
            .HasCurrentUserPermissionAsync("Contracts");

        return Content(
            hasPermission
                ? "Access Granted"
                : "Access Denied");
    }
}

