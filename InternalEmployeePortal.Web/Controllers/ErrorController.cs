using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using InternalEmployeePortal.Web.Models;

namespace InternalEmployeePortal.Web.Controllers;

[AllowAnonymous]
[Route("/Error")]
public class ErrorController : Controller
{
    
    [HttpGet]
    public IActionResult Index()
    {
        ViewData["RequestId"] = HttpContext.TraceIdentifier;
        return View("~/Views/Shared/Error.cshtml");
    }
}
