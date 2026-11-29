using Microsoft.Extensions.DependencyInjection;
using OLAF.Web.Htmx;

namespace OLAF.Web.Extensions;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddOlafWebServices(this IServiceCollection services)
	{
		services.AddScoped<HtmxResultFilter>();
		services.AddControllersWithViews(options => options.Filters.AddService<HtmxResultFilter>());
		services.AddRazorPages();

		return services;
	}
}
