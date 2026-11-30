using System.Security.Claims;
using System.Text;
using BallastLane.Application.Abstractions;
using BallastLane.Domain.Entities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BallastLane.Infrastructure.Security;

public sealed class JwtTokenProvider : ITokenProvider
{
    private readonly JwtOptions _options;
    private readonly IClock _clock;
    private readonly SigningCredentials _signingCredentials;

    public JwtTokenProvider(JwtOptions options, IClock clock)
    {
        _options = options;
        _clock = clock;

        var keyBytes = Encoding.UTF8.GetBytes(_options.Secret);
        if (keyBytes.Length < 32)
        {
            throw new InvalidOperationException("JWT Secret must be at least 32 bytes for HMAC-SHA256.");
        }

        _signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(keyBytes),
            SecurityAlgorithms.HmacSha256);
    }

    public TokenResult GenerateToken(User user)
    {
        var issuedAt = _clock.UtcNow;
        var expiresAt = issuedAt.AddHours(_options.ExpirationHours);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = issuedAt,
            NotBefore = issuedAt,
            Expires = expiresAt,
            SigningCredentials = _signingCredentials,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Name, user.FullName),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ])
        };

        var handler = new JsonWebTokenHandler();
        var token = handler.CreateToken(descriptor);
        return new TokenResult(token, expiresAt);
    }
}
