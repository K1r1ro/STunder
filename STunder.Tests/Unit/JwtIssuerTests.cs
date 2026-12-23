using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using STunder.Server;
using STunder.Shared;

namespace STunder.Tests.Unit;

public class JwtIssuerTests
{
    private const string Key = "stunder-tests-signing-key-with-enough-length-1234567890";
    private const string Issuer = "STunder";
    private const string Audience = "STunder.Client";

    private static readonly JwtOptions Options = new()
    {
        Key = Key,
        Issuer = Issuer,
        Audience = Audience,
        LifetimeHours = 6
    };

    private static readonly UserProfileDto Profile = new(
        JournalId: 1001,
        LastName: "Ветров",
        FirstName: "Алексей",
        MiddleName: "Иванович",
        Gender: 1,
        Age: 22,
        BirthDate: new DateOnly(2004, 5, 12),
        Group: "9/3-РПО-24/1",
        Cohort: "2024",
        Branch: "chit_coll",
        AvatarUrl: "https://example.test/avatar.png",
        Description: "Backend-разработчик",
        Tags: new[] { "C#", "MySQL" });

    [Fact]
    public void Issue_SetsClaimsAndLifetime()
    {
        var now = new DateTime(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);
        var token = new JwtIssuer(Options).Issue(Profile, now);

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);

        Assert.Equal(Issuer, jwt.Issuer);
        Assert.Contains(Audience, jwt.Audiences);
        Assert.Equal(now, jwt.ValidFrom);
        Assert.Equal(now.AddHours(6), jwt.ValidTo);

        Assert.Equal("1001", Claim(jwt, "sub"));
        Assert.Equal("Ветров Алексей Иванович", Claim(jwt, "name"));
        Assert.Equal("Ветров", Claim(jwt, "last_name"));
        Assert.Equal("Алексей", Claim(jwt, "first_name"));
        Assert.Equal("Иванович", Claim(jwt, "middle_name"));
        Assert.Equal("9/3-РПО-24/1", Claim(jwt, "group"));
        Assert.Equal("2024", Claim(jwt, "cohort"));
        Assert.Equal("chit_coll", Claim(jwt, "branch"));
        Assert.Equal("https://example.test/avatar.png", Claim(jwt, "avatar"));
        Assert.Equal("2004-05-12", Claim(jwt, "birth_date"));
        Assert.Equal("22", Claim(jwt, "age"));
        Assert.Equal("1", Claim(jwt, "gender"));
    }

    [Fact]
    public void Issue_WithEmptyOptionalFields_EmitsEmptyStrings()
    {
        var now = new DateTime(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);
        var profile = Profile with
        {
            MiddleName = null,
            Group = null,
            Cohort = null,
            Branch = null,
            AvatarUrl = null,
            BirthDate = null,
            Age = null,
            Gender = null
        };

        var token = new JwtIssuer(Options).Issue(profile, now);
        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);

        Assert.Equal("Ветров Алексей", Claim(jwt, "name"));
        Assert.Equal("", Claim(jwt, "middle_name"));
        Assert.Equal("", Claim(jwt, "group"));
        Assert.Equal("", Claim(jwt, "cohort"));
        Assert.Equal("", Claim(jwt, "branch"));
        Assert.Equal("", Claim(jwt, "avatar"));
        Assert.Equal("", Claim(jwt, "birth_date"));
        Assert.Equal("", Claim(jwt, "age"));
        Assert.Equal("", Claim(jwt, "gender"));
    }

    [Fact]
    public async Task Issue_TokenIsValidWithSameKeyAndInvalidWithAnotherKey()
    {
        var now = DateTime.UtcNow;
        var token = new JwtIssuer(Options).Issue(Profile, now);
        var handler = new JsonWebTokenHandler();

        var valid = await handler.ValidateTokenAsync(token, ValidationParameters(Key));
        Assert.True(valid.IsValid);
        Assert.Equal(Issuer, valid.Claims["iss"]);
        Assert.Equal("1001", valid.Claims["sub"]);

        var invalid = await handler.ValidateTokenAsync(token, ValidationParameters("another-signing-key-with-enough-length-1234567890"));
        Assert.False(invalid.IsValid);
    }

    private static TokenValidationParameters ValidationParameters(string key) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Issuer,
        ValidateAudience = true,
        ValidAudience = Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        ValidateLifetime = false
    };

    private static string? Claim(JsonWebToken token, string type)
        => token.Claims.FirstOrDefault(c => c.Type == type)?.Value;
}