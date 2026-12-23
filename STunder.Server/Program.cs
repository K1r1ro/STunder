using Microsoft.EntityFrameworkCore;
using STunder.Data.Data;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using STunder.Server;
using STunder.Server.Endpoints;


var builder = WebApplication.CreateBuilder(args); ///создаёт объект builder, внутри которого уже есть:
// конфигурация (appsettings.json), настройки сервера 

var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()!;
var journalOptions = builder.Configuration.GetSection("Journal").Get<JournalOptions>()!;

builder.Services.AddSingleton(jwtOptions);
builder.Services.AddSingleton(journalOptions);
builder.Services.AddSingleton<JwtIssuer>();

var connectionString = builder.Configuration.GetConnectionString("Default") //  Берет строку подключения  из ConnectionStrings:Default в appsettings.Development.json
    ?? throw new InvalidOperationException("Не задана строка подключения ConnectionStrings:Default");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySQL(connectionString));



builder.Services.AddHttpClient<JournalClient>(client =>
{
    client.BaseAddress = new Uri(journalOptions.BaseUrl);
    ///обязательные заголовки журнала. Без них nginx отдаёт 403
    client.DefaultRequestHeaders.Add("Origin", journalOptions.Origin);
    client.DefaultRequestHeaders.Add("Referer", journalOptions.Origin + "/");
    ///
});


builder.Services // ПРоверка JTW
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
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30) // cкидка по времени» при проверке срока токена
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapAuthEndpoints();
app.MapFeedEndpoints();
app.MapGroupsEndpoints();
app.MapChatsEndpoints();
app.MapNotificationsEndpoints();
app.MapResponsesEndpoints();

app.Run();
