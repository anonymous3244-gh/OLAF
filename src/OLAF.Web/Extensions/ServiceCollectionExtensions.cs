using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace OLAF.Web.Extensions;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddOlafWebServices(this IServiceCollection services)
	{
		services.AddControllersWithViews(options =>
			options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

		services.AddRazorPages();

		return services;
	}
}