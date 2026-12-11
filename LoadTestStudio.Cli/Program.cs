
using LoadTestStudio.Core.Components;
using LoadTestStudio.Engine.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();

services.AddLoadTestEngine();

using var serviceProvider =
    services.BuildServiceProvider(
        new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });

using var scope = serviceProvider.CreateScope();

var resolver = scope.ServiceProvider
    .GetRequiredService<IComponentResolver>();

Console.WriteLine("LoadTestStudio");
Console.WriteLine("Engine services initialized successfully.");
Console.WriteLine(
    $"Component resolver: {resolver.GetType().Name}");
