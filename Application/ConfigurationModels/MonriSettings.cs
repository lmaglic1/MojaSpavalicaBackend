namespace MojaSpavalica.Application.ConfigurationModels;

using MojaSpavalica.Domain.Enums;

public class MonriSettings
{
    public const string Section = "Monri";

    public MonriMode Mode { get; set; }

    public string MerchantKey { get; set; } = string.Empty;

    public string AuthenticityToken { get; set; } = string.Empty;

    public string FrontendOrigin { get; set; } = string.Empty;

    public bool HasValidConfiguration()
        => Mode == MonriMode.Disabled
            || ((Mode == MonriMode.Test || Mode == MonriMode.Live)
                && !string.IsNullOrWhiteSpace(MerchantKey)
                && !string.IsNullOrWhiteSpace(AuthenticityToken)
                && Uri.TryCreate(FrontendOrigin, UriKind.Absolute, out var origin)
                && origin.Scheme == Uri.UriSchemeHttps
                && origin.AbsolutePath == "/"
                && string.IsNullOrEmpty(origin.UserInfo + origin.Query + origin.Fragment));
}
