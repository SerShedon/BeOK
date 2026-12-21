namespace BeOk.Energy.Api.Configuration;

public sealed class AuthenticationOptions
{
    public const string SectionName = "Authentication";

    /// <summary>
    /// Enables real JWT authentication against Keycloak. When false (default outside Docker),
    /// a fixed development user is used so the API works without an identity provider.
    /// In the <c>Testing</c> environment a test authentication scheme is always used.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Public issuer/authority the browser visits (e.g. http://localhost:8080/realms/beok).
    /// Used to validate the token issuer and, when no explicit metadata address is set,
    /// to discover OIDC metadata.
    /// </summary>
    public string? Authority { get; set; }

    /// <summary>
    /// Internal OIDC metadata endpoint reachable from the API (e.g. http://keycloak:8080/...).
    /// Optional; needed when the API cannot reach the public authority host (container network).
    /// </summary>
    public string? MetadataAddress { get; set; }

    /// <summary>
    /// Expected audience of access tokens (the API client identifier).
    /// </summary>
    public string? Audience { get; set; }

    /// <summary>
    /// Required realm role to access domain endpoints.
    /// </summary>
    public string RequiredRole { get; set; } = "user";

    public string PolicyName => "user";
}
