namespace BallastLane.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Secret { get; init; } = "BallastLane-LocalDev-SuperSecretSigningKey-2026-Min32Chars!";
    public string Issuer { get; init; } = "BallastLane.Api";
    public string Audience { get; init; } = "BallastLane.Client";
    public int ExpirationHours { get; init; } = 24;
}
