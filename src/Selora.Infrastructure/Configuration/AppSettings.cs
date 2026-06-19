namespace Selora.Infrastructure.Configuration;

public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "Selora";
    public string Audience { get; set; } = "SeloraAdmin";
    public int ExpiryMinutes { get; set; } = 480;
}

public class AdminBootstrapSettings
{
    public const string SectionName = "AdminBootstrap";

    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
