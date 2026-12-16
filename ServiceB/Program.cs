
using ServiceB.Services;

var builder = WebApplication.CreateBuilder(args);

// Register gRPC services
builder.Services.AddGrpc();

var app = builder.Build();

// Map the Ticket Availability gRPC service
app.MapGrpcService<TicketAvailabilityService>();

app.MapGet("/", () =>
    "Ticket Availability Service is running. Use a gRPC client to communicate with it.");

app.Run();
