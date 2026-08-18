using CartGenie.Application.AiAssistant;
using CartGenie.Application.Cart;
using CartGenie.Application.Products;
using CartGenie.Application.Orders;
using Microsoft.Extensions.DependencyInjection;

namespace CartGenie.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IAiAssistantService, AiAssistantService>();
        services.AddScoped<IOrderService, OrderService>();

        return services;
    }
}
