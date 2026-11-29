using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OLAF.Application.Customers;
using OLAF.Contracts.Application.Authorization;
using OLAF.Contracts.Application.Customers;
using OLAF.Contracts.Persistence.Customers;
using OLAF.Identity.Claims;
using OLAF.Identity.Users;
using OLAF.Persistence.Customers;
using OLAF.Persistence.Persistence;
using OLAF.Web.Authorization;
using OLAF.Web.Extensions;
using System;
using System.Threading.Tasks;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration
	.GetConnectionString("DefaultConnection")
	?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(
	options => options.UseSqlServer(connectionString));

builder.Services
	.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = false)
	.AddRoles<IdentityRole>()
	.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddScoped<
	IUserClaimsPrincipalFactory<ApplicationUser>,
	ApplicationUserClaimsPrincipalFactory>();

builder.Services.ConfigureApplicationCookie(options =>
{
	options.Events.OnRedirectToLogin = context =>
	{
		if (context.Request.Path.StartsWithSegments("/api"))
		{
			context.Response.StatusCode = 401;
			return Task.CompletedTask;
		}

		context.Response.Redirect(context.RedirectUri);
		return Task.CompletedTask;
	};

	options.Events.OnRedirectToAccessDenied = context =>
	{
		if (context.Request.Path.StartsWithSegments("/api"))
		{
			context.Response.StatusCode = 403;
			return Task.CompletedTask;
		}

		var redirectUri = context.HttpContext.User.HasClaim(OlafClaimTypes.MustChangePassword, "true")
			? "/Identity/Account/ChangePassword"
			: context.RedirectUri;

		context.Response.Redirect(redirectUri);
		return Task.CompletedTask;
	};
});

builder.Services.AddAuthorization(options =>
{
	options.DefaultPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
		.RequireAuthenticatedUser()
		.RequireAssertion(context => !context.User.HasClaim(OlafClaimTypes.MustChangePassword, "true"))
		.Build();

	options.FallbackPolicy = options.DefaultPolicy;

	options.AddPolicy(
		AuthorizationPolicies.MustChangePassword,
		policy => policy
			.RequireAuthenticatedUser()
			.RequireClaim(OlafClaimTypes.MustChangePassword, "true"));

	options.AddPolicy(
		AuthorizationPolicies.Administrator,
		policy => policy
			.RequireAuthenticatedUser()
			.RequireRole(ApplicationRoles.Administrator)
			.RequireAssertion(context => !context.User.HasClaim(OlafClaimTypes.MustChangePassword, "true")));

	options.AddPolicy(
		AuthorizationPolicies.Manager,
		policy => policy
			.RequireAuthenticatedUser()
			.RequireRole(ApplicationRoles.Administrator, ApplicationRoles.RentalManager)
			.RequireAssertion(context => !context.User.HasClaim(OlafClaimTypes.MustChangePassword, "true")));

	options.AddPolicy(
		AuthorizationPolicies.CleaningStaff,
		policy => policy
			.RequireAuthenticatedUser()
			.RequireRole(ApplicationRoles.CleaningStaff)
			.RequireAssertion(context => !context.User.HasClaim(OlafClaimTypes.MustChangePassword, "true")));
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddSingleton<ICustomerRepository, InMemoryCustomerRepository>();
builder.Services.AddOlafWebServices();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
	app.UseDeveloperExceptionPage();
}
else
{
	app.UseExceptionHandler("/Error");
	app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapControllers();
app.MapRazorPages().WithStaticAssets();

app.Run();
