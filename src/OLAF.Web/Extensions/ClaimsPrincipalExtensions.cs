using System;
using System.Security.Claims;

namespace OLAF.Web.Extensions;

public static class ClaimsPrincipalExtensions
{
	public static string GetNameIdentifier(this ClaimsPrincipal source) =>
		source.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("The authenticated user identifier is missing.");
}
