using Microsoft.Extensions.DependencyInjection;

namespace OLAF.Web.Extensions;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddOlafWebServices(this IServiceCollection services)
	{
		services.AddRazorPages();

		return services;
	}
}
