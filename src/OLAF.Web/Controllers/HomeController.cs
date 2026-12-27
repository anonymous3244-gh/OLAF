using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace OLAF.Web.Controllers;

public sealed class HomeController : Controller
{
	public IActionResult Index()
		=> View();

	public IActionResult Privacy()
		=> View();

	[AllowAnonymous]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	[IgnoreAntiforgeryToken]
	public IActionResult Error()
	{
		ViewData["RequestId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
		return View();
	}
}