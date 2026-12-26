var builder = DistributedApplication.CreateBuilder(args);

var redis = builder.AddRedis("redis");

builder.AddDotnetProject("movecar-api", "../MoveCar.Api/MoveCar.Api.csproj")
       .WithReference(redis);

builder.Build().Run();
