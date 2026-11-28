using BallastLane.Application.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace BallastLane.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreateTask>();
        services.AddScoped<ListTasks>();
        services.AddScoped<GetTask>();
        services.AddScoped<UpdateTask>();
        services.AddScoped<DeleteTask>();
        return services;
    }
}
