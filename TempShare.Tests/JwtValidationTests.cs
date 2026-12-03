using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace TempShare.Tests;

public class JwtValidationTests
{
    [Fact]
    public void BearerOptions_EnforceIssuerAndAudienceFromConfiguration()
    {
        using TempShareFactory factory = new();
        var options = factory.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>();
        TokenValidationParameters validation = options.Get(JwtBearerDefaults.AuthenticationScheme)
            .TokenValidationParameters;

        Assert.True(validation.ValidateIssuer, "JWT issuer validation must be enabled.");
        Assert.True(validation.ValidateAudience, "JWT audience validation must be enabled.");
        Assert.Equal(TempShareFactory.Issuer, validation.ValidIssuer);
        Assert.Equal(TempShareFactory.Audience, validation.ValidAudience);
        Assert.InRange(validation.ClockSkew, TimeSpan.Zero, TimeSpan.FromMinutes(1));
    }
}
