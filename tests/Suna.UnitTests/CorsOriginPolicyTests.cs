using Suna.Api.Cors;

namespace Suna.UnitTests;

public sealed class CorsOriginPolicyTests
{
    private static readonly CorsOptions _options = new()
    {
        AllowedOrigins = ["https://app.example.com"],
        VercelPreview = new VercelPreviewOptions { ProjectSlug = "suna-web", TeamSlug = "team" },
    };

    [Theory]
    [InlineData("https://app.example.com")]
    [InlineData("https://suna-web-git-branch-team.vercel.app")]
    public void Accepts_a_configured_origin(string origin) =>
        Assert.True(CorsOriginPolicy.IsAllowed(origin, _options));

    [Theory]
    [InlineData("http://app.example.com")]
    [InlineData("https://app.example.com.evil.com")]
    [InlineData("https://app.example.com:8443")]
    [InlineData("null")]
    [InlineData("http://suna-web-git-branch-team.vercel.app")]
    [InlineData("https://suna-web-git-branch-team.vercel.app:8443")]
    [InlineData("https://suna-web--team.vercel.app")]
    [InlineData("https://other-git-branch-team.vercel.app")]
    [InlineData("https://suna-web-git-branch-other.vercel.app")]
    [InlineData("https://suna-web-x-team.vercel.app.evil.com")]
    public void Refuses_any_other_origin(string origin) =>
        Assert.False(CorsOriginPolicy.IsAllowed(origin, _options));

    [Fact]
    public void Refuses_a_preview_when_no_project_is_configured() =>
        Assert.False(CorsOriginPolicy.IsAllowed("https://suna-web-git-branch-team.vercel.app", new CorsOptions()));
}
