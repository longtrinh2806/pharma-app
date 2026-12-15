var builder = DistributedApplication.CreateBuilder(args);

var pgUsername = builder.AddParameter("pg-user", "longtk5");
var pgPassword = builder.AddParameter("pg-password", "12345");
var rabbitmqUsername = builder.AddParameter("rm-user", "longtk5");
var rabbitmqPassword = builder.AddParameter("rm-password", "12345");

// 1. Define Infrastructure (Containers)
// var postgres = builder.AddPostgres("postgres", userName: pgUsername, password: pgPassword, port: 5432)
//     .WithDataVolume("pharma-postgres-data-v2")
//     .AddDatabase("pharma-db");
//
// var redis = builder.AddRedis("redis", port: 6379)
//     .WithRedisInsight();
//
// var rabbitmq = builder.AddRabbitMQ("rabbitmq", userName: rabbitmqUsername, password: rabbitmqPassword, port: 5672)
//     .WithManagementPlugin();

// 2. Add Identity API
var identityApi = builder.AddProject<Projects.Pharma_Identity_API>("identity-api");
    // .WithReference(postgres)
    // .WithReference(redis)
    // .WithReference(rabbitmq)
    // .WaitFor(postgres)
    // .WaitFor(redis)
    // .WaitFor(rabbitmq)
    // .WithEnvironment("DB_CONNECTION_STRING", postgres)
    // .WithEnvironment("READONLY_DB_CONNECTION_STRING", postgres)
    // .WithEnvironment("REDIS_CONNECTION_STRING", redis)
    // .WithEnvironment("RABBITMQ_CONNECTION_STRING", rabbitmq);

// 3. Add Document Service
var documentApi = builder.AddProject<Projects.Pharma_Document_API>("document-api");
    // .WithReference(postgres)
    // .WithReference(redis)
    // .WaitFor(postgres)
    // .WaitFor(redis)
    // .WithEnvironment("DB_CONNECTION_STRING", postgres)
    // .WithEnvironment("READONLY_DB_CONNECTION_STRING", postgres)
    // .WithEnvironment("REDIS_CONNECTION_STRING", redis);

// 4. Add Notification Service
builder.AddProject<Projects.Pharma_Notification_API>("notification-api");

// 5. Add AI Assistant Service
var aiAssistantApi = builder.AddProject<Projects.Pharma_AiAssistant_API>("ai-assistant-api");

// 6. Add API Gateway
builder.AddProject<Projects.Pharma_ApiGateway>("api-gateway")
    .WithReference(identityApi)
    .WithReference(documentApi)
    .WithReference(aiAssistantApi)
    .WaitFor(identityApi)
    .WaitFor(documentApi)
    .WaitFor(aiAssistantApi);

builder.Build().Run();
