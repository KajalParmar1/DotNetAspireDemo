var builder = DistributedApplication.CreateBuilder(args);

var cache = builder.AddRedis("cache")
    .WithRedisInsight();

var apiService = builder.AddDotnetProject("apiservice", "../DotNetAspireDemo.ApiService/DotNetAspireDemo.ApiService.csproj")
    .WithReference(cache)
    .WaitFor(cache)
    .WithHttpHealthCheck("/health");

builder.AddDotnetProject("webfrontend", "../DotNetAspireDemo.Web/DotNetAspireDemo.Web.csproj")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(apiService)
    .WaitFor(apiService);

builder.Build().Run();
