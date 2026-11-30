using System.Text;
using System.Text.Json;
using BallastLane.Api.Contracts;
using BallastLane.Api.Middleware;
using BallastLane.Domain.Common;
using BallastLane.Infrastructure;
using BallastLane.Infrastructure.Configuration;
using BallastLane.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

var envValues = DotEnvLoader.LoadFromAncestorDotEnv();

var builder = WebApplication.CreateBuilder(args);

if (envValues.Count > 0)
{
    builder.Configuration.AddInMemoryCollection(envValues);
}

var jsonSerializerOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
};

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var fieldErrors = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .ToDictionary(
                    entry => string.IsNullOrWhiteSpace(entry.Key) ? "body" : ToCamelCaseKey(entry.Key),
                    entry => entry.Value!.Errors
                        .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage)
                        .ToArray());

            if (fieldErrors.Count == 0)
            {
                fieldErrors["body"] = ["Request payload is invalid."];
            }

            var response = new ApiErrorResponse(
                ErrorCodes.ValidationError,
                "One or more validation errors occurred.",
                fieldErrors);

            return new BadRequestObjectResult(response);
        };
    });

var jwtOptions = DependencyInjection.BindJwtOptions(builder.Configuration);
builder.Services.AddBallastLaneServices(builder.Configuration, jwtOptions);

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendOrigin", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                if (!context.Response.HasStarted)
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json; charset=utf-8";
                    var payload = new ApiErrorResponse(
                        ErrorCodes.Unauthorized,
                        "Authentication is required to access this resource.");
                    await context.Response.WriteAsync(JsonSerializer.Serialize(payload, jsonSerializerOptions));
                }
            },
            OnForbidden = async context =>
            {
                if (!context.Response.HasStarted)
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json; charset=utf-8";
                    var payload = new ApiErrorResponse(
                        ErrorCodes.Unauthorized,
                        "You do not have permission to access this resource.");
                    await context.Response.WriteAsync(JsonSerializer.Serialize(payload, jsonSerializerOptions));
                }
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await initializer.InitializeAsync();
}

app.UseMiddleware<UnhandledExceptionMiddleware>();
app.UseRouting();
app.UseCors("FrontendOrigin");
app.UseAuthentication();
app.UseAuthorization();

app.UseStatusCodePages(async statusCodeContext =>
{
    var httpContext = statusCodeContext.HttpContext;
    if (httpContext.Response.StatusCode == StatusCodes.Status404NotFound &&
        !httpContext.Response.HasStarted &&
        httpContext.Request.Path.StartsWithSegments("/api"))
    {
        httpContext.Response.ContentType = "application/json; charset=utf-8";
        var payload = new ApiErrorResponse(
            ErrorCodes.NotFound,
            "The requested endpoint was not found.");
        await httpContext.Response.WriteAsync(JsonSerializer.Serialize(payload, jsonSerializerOptions));
    }
});

app.MapControllers();

app.Run();

static string ToCamelCaseKey(string key)
{
    var clean = key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key;
    if (string.IsNullOrEmpty(clean) || char.IsLower(clean[0]))
    {
        return clean;
    }

    return char.ToLowerInvariant(clean[0]) + clean[1..];
}

public partial class Program;
