using System.IdentityModel.Tokens.Jwt;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MoneyTrack.Api.Auth;
using MoneyTrack.Api.Contracts;
using MoneyTrack.Api.Data;
using MoneyTrack.Api.Demo;
using MoneyTrack.Api.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<SandboxStore>();
if (builder.Environment.IsDevelopment())
    builder.Services.AddOpenApi(options => ConfigureOpenApi(options, useRelativeServer: false));
builder.Services.AddOpenApi("public", options => ConfigureOpenApi(options, useRelativeServer: true));

static void ConfigureOpenApi(OpenApiOptions options, bool useRelativeServer)
{
    options.ShouldInclude = description =>
    {
        var sandbox = description.RelativePath?.StartsWith("api/sandbox/", StringComparison.Ordinal) == true;
        return sandbox == useRelativeServer;
    };
    options.AddSchemaTransformer((schema, context, cancellationToken) =>
    {
        var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
        if (type == typeof(TransactionType))
        {
            schema.Type = JsonSchemaType.String;
            schema.Enum = Enum.GetNames<TransactionType>()
                .Select(name => (JsonNode)JsonValue.Create(name)!).ToList();
            schema.Format = null;
        }
        return Task.CompletedTask;
    });
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info.Title = useRelativeServer ? "MoneyTrack API Sandbox" : "MoneyTrack API";
        if (useRelativeServer)
        {
            document.Servers = [new OpenApiServer { Url = "/" }];
            document.Info.Description = "Create a sandbox session with POST /api/sandbox/session, copy accessToken, and select Authorize. The token expires after 30 minutes. Each session uses independent temporary memory; no real accounts, ledger records or cookies are read or changed. Up to 50 categories and 100 transactions per session.";
        }
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = useRelativeServer ? "Sandbox token" : "JWT"
        };
        return Task.CompletedTask;
    });
    options.AddOperationTransformer((operation, context, cancellationToken) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        if (context.Description.ActionDescriptor is ControllerActionDescriptor action)
            operation.OperationId = $"{action.ControllerName}_{action.ActionName}";
        var sandboxProtected = useRelativeServer && context.Description.RelativePath != "api/sandbox/session";
        if (sandboxProtected || (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any()))
        {
            operation.Security = [new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
            }];
            operation.Responses ??= new OpenApiResponses();
            operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Unauthorized" });
            operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Forbidden" });
        }
        if (useRelativeServer)
        {
            operation.Responses ??= new OpenApiResponses();
            operation.Responses.TryAdd("429", new OpenApiResponse { Description = "Rate or session capacity limit exceeded" });
            if (context.Description.RelativePath?.Contains("{id}", StringComparison.Ordinal) == true)
                operation.Responses.TryAdd("404", new OpenApiResponse { Description = "Resource not found in this sandbox" });
            if (sandboxProtected && context.Description.HttpMethod is "POST" or "PUT" or "DELETE")
                operation.Responses.TryAdd("409", new OpenApiResponse { Description = "Sandbox resource conflict or capacity limit" });
        }
        if (context.Description.HttpMethod == "POST" &&
            context.Description.RelativePath?.StartsWith("api/auth/") == true)
        {
            operation.Parameters ??= new List<IOpenApiParameter>();
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-MoneyTrack-CSRF", In = ParameterLocation.Header, Required = true,
                Description = "Required value: 1",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String }
            });
        }
        return Task.CompletedTask;
    });
}
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddDbContext<MoneyTrackDbContext>(options =>
    options.UseMySQL(DatabaseOptions.ConnectionString(builder.Configuration)));
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("mysql");

builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = AccountPassword.MinimumLength;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireDigit = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredUniqueChars = 1;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.AllowedForNewUsers = true;
}).AddRoles<IdentityRole>().AddEntityFrameworkStores<MoneyTrackDbContext>().AddSignInManager();

var tokenOptions = builder.Configuration.GetSection("Auth").Get<JwtTokenOptions>() ?? new JwtTokenOptions();
if (tokenOptions.AccessMinutes <= 0 || tokenOptions.RefreshDays <= 0)
    throw new InvalidOperationException("Token lifetimes must be positive.");
var key = tokenOptions.GetSigningKey();
builder.Services.AddSingleton(tokenOptions);
builder.Services.AddScoped<TokenService>();

var publicOrigin = builder.Configuration["PublicApi:OriginKey"];
if (!builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(publicOrigin))
    throw new InvalidOperationException("PublicApi:OriginKey is required outside Development.");
if (!builder.Environment.IsDevelopment()) builder.Services.AddPublicRateLimits();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = tokenOptions.Issuer,
        ValidateAudience = true,
        ValidAudience = tokenOptions.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = key,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        NameClaimType = JwtRegisteredClaimNames.Sub,
        RoleClaimType = "role"
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var subject = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            var sessionId = context.Principal?.FindFirst(JwtTokenOptions.SessionClaim)?.Value;
            var db = context.HttpContext.RequestServices.GetRequiredService<MoneyTrackDbContext>();
            var now = DateTime.UtcNow;
            if (subject is null || sessionId is null || !await db.RefreshSessions.AnyAsync(
                session => session.Id == sessionId && session.UserId == subject
                    && session.RevokedAtUtc == null && session.ExpiresAtUtc > now,
                context.HttpContext.RequestAborted))
                context.Fail("Session is no longer active.");
        }
    };
});
builder.Services.AddAuthorization();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:ApplyMigrations"))
    {
        var db = scope.ServiceProvider.GetRequiredService<MoneyTrackDbContext>();
        await db.Database.MigrateAsync();
    }

    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in new[] { JwtTokenOptions.MemberRole, JwtTokenOptions.AdminRole })
    {
        if (!await roles.RoleExistsAsync(role))
        {
            var result = await roles.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
                throw new InvalidOperationException("Failed to initialize roles.");
        }
    }
}

app.UseExceptionHandler();
if (!app.Environment.IsDevelopment()) app.UsePublicOrigin(publicOrigin!);
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapGet("/version", () => Results.Text(app.Configuration["RAILWAY_GIT_COMMIT_SHA"] ?? "local")).ExcludeFromDescription();
app.MapGet("/api/status", () => Results.Ok(new { service = "MoneyTrack", status = "ready", version = typeof(Program).Assembly.GetName().Version!.ToString(3) }));
app.MapControllers();
app.MapOpenApi("/api/openapi/{documentName}.json");
app.UseSwaggerUI(options =>
{
    options.RoutePrefix = "api/swagger";
    options.SwaggerEndpoint("/api/openapi/public.json", "MoneyTrack API v1");
});
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "MoneyTrack API v1"));
}
app.Run();
