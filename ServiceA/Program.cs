using ServiceA.OpenApi;

using ServiceB;
using ServiceA.Soap;
using ServiceA.Authentication;
using SoapCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

public partial class Program
{
    private static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllers();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "SCM-4238 Events Booking API",
        Version = "v1",
        Description = "REST API for the Events Booking System. Authentication uses JWT Bearer tokens."
    });

    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter your JWT token."
    });

    options.OperationFilter<AuthorizeCheckOperationFilter>();
});
 

        // JWT Authentication
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = JwtSettings.Issuer,

                    ValidateAudience = true,
                    ValidAudience = JwtSettings.Audience,

                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(JwtSettings.SecretKey))
                };

                // Allow JWT in WebSocket query string
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Query["access_token"];

                        if (!string.IsNullOrEmpty(token) &&
                            context.HttpContext.Request.Path.StartsWithSegments("/ws"))
                        {
                            context.Token = token;
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        builder.Services.AddAuthorization();

        // gRPC Client - supports local and Docker environments
        builder.Services.AddGrpcClient<TicketAvailability.TicketAvailabilityClient>(options =>
        {
            var serviceBUrl =
                Environment.GetEnvironmentVariable("SERVICE_B_URL")
                ?? "http://localhost:5021";

            options.Address = new Uri(serviceBUrl);
        });

        builder.Services.AddSoapCore();
        builder.Services.AddSingleton<AvailabilitySoapService>();
        builder.Services.AddSingleton<ServiceA.WebSockets.WebSocketManager>();

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

        app.UseHttpsRedirection();

        app.UseAuthentication();
        app.UseAuthorization();

        app.UseWebSockets();

        app.Map("/ws", async context =>
        {
            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = 400;
                return;
            }

            var socket = await context.WebSockets.AcceptWebSocketAsync();

            var manager = context.RequestServices
                .GetRequiredService<ServiceA.WebSockets.WebSocketManager>();

            await ServiceA.WebSockets.WebSocketHandler.HandleAsync(socket, manager);
        }).RequireAuthorization();

        app.MapControllers();

        ((IApplicationBuilder)app).UseSoapEndpoint<AvailabilitySoapService>(
            "/AvailabilityService.asmx",
            new SoapEncoderOptions(),
            SoapSerializer.XmlSerializer
        );

        app.Run();
    }
}
