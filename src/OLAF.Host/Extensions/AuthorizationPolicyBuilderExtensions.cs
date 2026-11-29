using Microsoft.AspNetCore.Authorization;

namespace OLAF.Host.Extensions;

public static class AuthorizationPolicyBuilderExtensions
{
	public static AuthorizationPolicyBuilder RequireNoClaim(this AuthorizationPolicyBuilder source, string type, string value)
		=> source.RequireAssertion(context => !context.User.HasClaim(type, value));
}
