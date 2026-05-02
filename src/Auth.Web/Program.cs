using Auth.Web.Core.DTOs;
using Auth.Web.Core.Interfaces;
using Auth.Web.Infrastruture.Data;
using Auth.Web.Infrastruture.Repository;
using Auth.Web.Infrastruture.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<GeminiOptions>(builder.Configuration.GetSection("Gemini"));
builder.Services.AddDbContext<AuthDbContext>(opts=>opts.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"),sql=>sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null)));


// ── Services ──────────────────────────────────────────────────────────────────
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddHttpClient<AiModelService>(client=>client.Timeout=TimeSpan.FromMinutes(10));

// ── JWT Authentication ────────────────────────────────────────────────────────
var jwtKey = builder.Configuration["Jwt:Key"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opts =>
    {
        opts.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

// ── Authorization Policies ────────────────────────────────────────────────────
builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
    opts.AddPolicy("UserOrAdmin", p => p.RequireRole("User", "Admin"));
});

// ── Swagger ───────────────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Auth Service API",
        Version = "v1",
        Description = "Handles registration, OTP verification, login, and JWT issuance."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization. Enter: Bearer {token}",
        Name = "Authorization",
        In = ParameterLocation.Header,

        // 💡 Recommendation: Update Type to Http for OpenAPI 3+ compliance
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT"
    });

    // ✅ v10+ Delegate approach using OpenApiSecuritySchemeReference
    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        // Note the case exactly matches the definition name "Bearer"
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});











var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Auth Service v1");
    c.RoutePrefix = "swagger";
});
app.UseAuthentication();
app.UseAuthorization();


// ── Auto-migrate ──────────────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
    Console.WriteLine("Before migration");
    db.Database.Migrate();
    Console.WriteLine("After migration");
}










var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};






// ── Endpoints ─────────────────────────────────────────────────────────────────
var auth = app.MapGroup("/api/auth")
    .WithTags("Authentication")
    .WithOpenApi();

// POST /api/auth/register
auth.MapPost("/register", async (RegisterRequest req, IAuthService authSvc) =>
{
    if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password))
        return Results.BadRequest(new ErrorResponse("Email and password are required.", 400));
    if (req.Password.Length < 6)
        return Results.BadRequest(new ErrorResponse("Password must be at least 6 characters.", 400));

    var (success, message) = await authSvc.RegisterAsync(req.Email, req.Password);
    return success
        ? Results.Ok(new MessageResponse(message))
        : Results.Conflict(new ErrorResponse(message, 409));
})
.WithSummary("Register a new user")
.WithDescription("Creates a new account and sends a 6-digit OTP to the provided email.")
.AllowAnonymous();


var aiRouter = app.MapGroup("api/ai").WithTags(" Ai Model Services").AllowAnonymous();
aiRouter.MapPost("/generate", async (AiRequest req, AiModelService phi3Service) =>
{
    var (success, massage, result) = await phi3Service.AskPhi2(req.Prompt);

    return success ? Results.Ok(new MessageResponse(result)) : Results.Conflict(new ErrorResponse(massage, 409));

}).WithSummary("Call the Ai Model")
.WithDescription("We used local Ollama AI Model").AllowAnonymous();



aiRouter.MapPost("/gemmini", async (AiRequest req, AiModelService aiModelServices) =>
{
    var (success,message,res)=await aiModelServices.GemminiAiModel(req.Prompt,CancellationToken.None)    ;
    return success ? Results.Ok(new MessageResponse(res)) : Results.Conflict(new ErrorResponse(message, 409));
}).WithSummary("Used Cloude Gemmini Model").WithDescription("Gemmini").AllowAnonymous();

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.Run();





record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
