using System.Reflection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using QuoteBoosters.Api.Auth;
using QuoteBoosters.Api.Errors;
using QuoteBoosters.Core;
using QuoteBoosters.Core.Abstractions;
using QuoteBoosters.Core.Services;
using QuoteBoosters.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
const string SecretsHint = "En développement : dotnet user-secrets set \"{0}\" \"...\" --project src/QuoteBoosters.Api (voir README).";

// --- Configuration -------------------------------------------------------------
var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Chaîne de connexion 'ConnectionStrings:Default' manquante. "
        + string.Format(SecretsHint, "ConnectionStrings:Default"));

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
if (System.Text.Encoding.UTF8.GetByteCount(jwt.Key) < 32)
    throw new InvalidOperationException("Clé JWT 'Jwt:Key' manquante ou trop courte (32 octets minimum). "
        + string.Format(SecretsHint, "Jwt:Key"));

var currency = builder.Configuration.GetSection(CurrencyOptions.SectionName).Get<CurrencyOptions>() ?? new CurrencyOptions();
if (currency.StartingCoins < 0 || currency.DailyReward < 0 || currency.DailyRewardCooldownHours < 0)
    throw new InvalidOperationException("La section 'Currency' contient des valeurs négatives.");

// --- Services ------------------------------------------------------------------
builder.Services.AddSingleton(jwt);
builder.Services.AddSingleton(currency);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IRandomProvider, SystemRandomProvider>();
builder.Services.AddInfrastructure(connectionString);

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<WalletService>();
builder.Services.AddScoped<BoosterService>();
builder.Services.AddScoped<CollectionService>();
builder.Services.AddSingleton<JwtTokenService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // garde "sub" tel quel
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = JwtTokenService.CreateSigningKey(jwt.Key),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = JwtRegisteredClaimNames.UniqueName,
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "QuoteBoosters API", Version = "v1" });
    var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(xml)) options.IncludeXmlComments(xml);

    var scheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Collez le jeton renvoyé par /api/auth/login (sans le préfixe Bearer).",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" },
    };
    options.AddSecurityDefinition("Bearer", scheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { [scheme] = Array.Empty<string>() });
});

// --- Pipeline ------------------------------------------------------------------
var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();   // / -> wwwroot/index.html
app.UseStaticFiles(new StaticFileOptions
{
    // Front sans build : le navigateur revalide toujours (ETag) pour voir vos modifications.
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache",
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
