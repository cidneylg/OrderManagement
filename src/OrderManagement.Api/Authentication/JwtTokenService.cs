using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace OrderManagement.Api.Authentication;

public sealed class JwtTokenService
{
    private readonly JwtOptions _options;
    private readonly SigningCredentials _signingCredentials;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;

        var securityKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(_options.SigningKey));

        _signingCredentials = new SigningCredentials(
                                            securityKey,
                                            SecurityAlgorithms.HmacSha256);    
    }

    public string CreateToken(string userName, string role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        ArgumentException.ThrowIfNullOrWhiteSpace(role);

        var now = DateTime.UtcNow;

        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = userName,
            [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
            ["name"] = userName,
            ["role"] = role
        };
        
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(_options.ExpirationMinutes),
            Claims = claims,
            SigningCredentials = _signingCredentials
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);

    }
}
