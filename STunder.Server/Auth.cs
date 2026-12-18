using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using STunder.Shared;

namespace STunder.Server;

public sealed class JournalOptions
{
    public string BaseUrl { get; set; } = "";
    public string ApplicationKey { get; set; } = "";
    public string Origin { get; set; } = "https://journal.top-academy.ru"; 
}
public sealed class JwtOptions
{
    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "STunder";
    public string Audience { get; set; } = "STunder.Client";
    public int LifetimeHours { get; set; } = 6;
}

public sealed class JournalCredentialsException : Exception
{
    public JournalCredentialsException() : base("Неверный логин или пароль журнала") { }
}