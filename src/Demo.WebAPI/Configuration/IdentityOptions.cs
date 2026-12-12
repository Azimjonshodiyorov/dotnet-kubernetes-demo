namespace Demo.WebAPI.Configuration;

public sealed class IdentityOptions
{
    public const string SectionName = "Identity";

    public bool Enabled { get; set; } = true;

    public string Authority { get; set; } = string.Empty;

    public string Audience { get; set; } = "demo-api";
}
