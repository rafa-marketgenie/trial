using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using trial.Data;
using trial.Repositories;
using trial.Services;
using trial.Utils;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add controller services
// Enums as names ("View", "Edit", "Owner") in requests and responses; numbers are still accepted.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()                               // refresh-token cookie
              .WithExposedHeaders(TokenService.AccessTokenHeader); // fresh token after create/delete
    });
});

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // "Authorize" button in Swagger UI: paste the token from /api/Auth/login (without "Bearer ").
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>  
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.AddScoped<INoteRepository, NoteRepository>();
builder.Services.AddScoped<INoteGroupRepository, NoteGroupRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPermissionPolicyRepository, PermissionPolicyRepository>();

builder.Services.AddScoped<INoteService, NoteService>();
builder.Services.AddScoped<INoteGroupService, NoteGroupService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IPermissionPolicyService, PermissionPolicyService>();

builder.Services.AddScoped<TokenService>();

// Resolved here, not inside the callback below, so a missing secret stops the app at startup
// instead of failing the first authenticated request.
var signingKey = TokenService.CreateSigningKey(builder.Configuration);

builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["ApiSettings:Issuer"],
            ValidAudience = builder.Configuration["ApiSettings:Audience"],
            IssuerSigningKey = signingKey
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Services signal failures with exceptions; this turns them into ProblemDetails responses.
// Anything unmapped is a bug: 500 with a generic message, so internals don't leak to the client.
// Logging happens here, not in the built-in middleware (silenced in appsettings.json), so expected
// 4xx outcomes don't fill the log with error-level stack traces.
app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
    var status = error switch
    {
        KeyNotFoundException => StatusCodes.Status404NotFound,
        UnauthorizedAccessException => StatusCodes.Status403Forbidden,
        ArgumentException => StatusCodes.Status400BadRequest,
        ConflictException => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError
    };
    if (status == StatusCodes.Status500InternalServerError)
        logger.LogError(error, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
    else
        logger.LogInformation("{Status} on {Method} {Path}: {Message}", status, context.Request.Method, context.Request.Path, error!.Message);

    var title = status == StatusCodes.Status500InternalServerError ? "An unexpected error occurred." : error!.Message;
    await Results.Problem(statusCode: status, title: title).ExecuteAsync(context);
}));

app.UseCors("AllowFrontend"); // before auth, so preflight requests and 401 responses carry CORS headers
app.UseAuthentication();
app.UseAuthorization();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Enable routing for controllers
app.MapControllers();

app.Run();

