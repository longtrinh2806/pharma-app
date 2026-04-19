var builder = DistributedApplication.CreateBuilder(args);

// 1. Define Infrastructure (Containers)
var postgres = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("pharma-db");

var redis = builder.AddRedis("redis")
    .WithRedisInsight();

var rabbitmq = builder.AddRabbitMQ("rabbitmq")
    .WithManagementPlugin();

// 2. Add Identity API
builder.AddProject<Projects.Pharma_Identity_API>("identity-api")
    .WithReference(postgres)
    .WithReference(redis)
    .WithReference(rabbitmq)
    .WaitFor(postgres)
    .WaitFor(redis)
    .WaitFor(rabbitmq)
    .WithEnvironment("DB_CONNECTION_STRING", postgres)
    .WithEnvironment("READONLY_DB_CONNECTION_STRING", postgres)
    .WithEnvironment("REDIS_CONNECTION_STRING", redis)
    .WithEnvironment("RABBITMQ_CONNECTION_STRING", rabbitmq);

// 3. Add Notification Service
builder.AddProject<Projects.Pharma_Notification_API>("notification-api")
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq)
    .WaitFor(postgres)
    .WaitFor(redis)
    .WithEnvironment("RABBITMQ_CONNECTION_STRING", rabbitmq);

builder.Build().Run();
