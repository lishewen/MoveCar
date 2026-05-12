var builder = DistributedApplication.CreateBuilder(args);

var redis = builder.AddRedis("redis");

builder.AddProject<Projects.MoveCar_Api>("movecar-api")
       .WithReference(redis);

builder.Build().Run();
