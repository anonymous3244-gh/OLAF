using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OLAF.Application.Cleaning;
using OLAF.Application.Customers;
using OLAF.Application.Facilities;
using OLAF.Application.Reservations;
using OLAF.Contracts.Application.Authorization;
using OLAF.Contracts.Application.Cleaning;
using OLAF.Contracts.Application.Customers;
using OLAF.Contracts.Application.Facilities;
using OLAF.Contracts.Application.Reservations;
using OLAF.Contracts.Persistence.Cleaning;
using OLAF.Contracts.Persistence.Customers;
using OLAF.Contracts.Persistence.Facilities;
using OLAF.Contracts.Persistence.Reservations;
using OLAF.Host.Extensions;
using OLAF.Identity.Claims;
using OLAF.Identity.Users;
using OLAF.Persistence.Cleaning;
using OLAF.Persistence.Customers;
using OLAF.Persistence.Facilities;
using OLAF.Persistence.Reservations;
using OLAF.Persistence.Persistence;
using OLAF.Web.Authorization;
using OLAF.Web.Extensions;
using System;
using System.Threading.Tasks;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
	?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

builder.Services
	.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = false)
	.AddRoles<IdentityRole>()
	.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, ApplicationUserClaimsPrincipalFactory>();

builder.Services.ConfigureApplicationCookie(options =>
{
	options.Events.OnRedirectToAccessDenied = context =>
	{
		var redirectUri = context.HttpContext.User.HasClaim(OlafClaimTypes.MustChangePassword, "true")
			? "/Identity/Account/ChangePassword"
			: context.RedirectUri;

		context.Response.Redirect(redirectUri);

		return Task.CompletedTask;
	};
});

builder.Services.AddAuthorization(options =>
{
	options.DefaultPolicy = new AuthorizationPolicyBuilder()
		.RequireAuthenticatedUser()
		.RequireNoClaim(OlafClaimTypes.MustChangePassword, "true")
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
			.RequireNoClaim(OlafClaimTypes.MustChangePassword, "true"));

	options.AddPolicy(
		AuthorizationPolicies.Manager,
		policy => policy
			.RequireAuthenticatedUser()
			.RequireRole(ApplicationRoles.Administrator, ApplicationRoles.RentalManager)
			.RequireNoClaim(OlafClaimTypes.MustChangePassword, "true"));

	options.AddPolicy(
		AuthorizationPolicies.CleaningStaffOrManager,
		policy => policy
			.RequireAuthenticatedUser()
			.RequireRole(ApplicationRoles.Administrator, ApplicationRoles.RentalManager, ApplicationRoles.CleaningStaff)
			.RequireNoClaim(OlafClaimTypes.MustChangePassword, "true"));

	options.AddPolicy(
		AuthorizationPolicies.CleaningStaff,
		policy => policy
			.RequireAuthenticatedUser()
			.RequireRole(ApplicationRoles.CleaningStaff)
			.RequireNoClaim(OlafClaimTypes.MustChangePassword, "true"));
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICleaningService, CleaningService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IFacilityService, FacilityService>();
builder.Services.AddScoped<IReservationService, ReservationService>();
builder.Services.AddSingleton<ICleaningRepository, InMemoryCleaningRepository>();
builder.Services.AddSingleton<ICustomerRepository, InMemoryCustomerRepository>();
builder.Services.AddSingleton<IFacilityRepository, InMemoryFacilityRepository>();
builder.Services.AddSingleton<IReservationRepository, InMemoryReservationRepository>();
builder.Services.AddOlafWebServices();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
	app.UseDeveloperExceptionPage();
}
else
{
	app.UseExceptionHandler("/Home/Error");
	app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapControllerRoute(
	name: "default",
	pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages().WithStaticAssets();

app.Run();
