namespace PolyBucket.Api.Settings;

public class ImpersonationSettings
{
    public bool Enabled { get; set; }

    public int AccessTokenExpiryMinutes { get; set; } = 30;
}
