using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Web_GestCom.Auth;
using Xunit;

namespace Web_GestCom.Tests.Auth;

public class ProxyDeConfianceTests
{
    /// <summary>Passe la requête par le vrai middleware, avec la configuration de l'application.</summary>
    internal static async Task AppliquerAsync(
        HttpContext context, string adresseDeConnexion, string? forwardedFor, string? forwardedProto = null)
    {
        context.Connection.RemoteIpAddress = IPAddress.Parse(adresseDeConnexion);
        context.Request.Scheme = "http";
        if (forwardedFor is not null)
            context.Request.Headers["X-Forwarded-For"] = forwardedFor;
        if (forwardedProto is not null)
            context.Request.Headers["X-Forwarded-Proto"] = forwardedProto;

        using var services = new ServiceCollection().AddOptions().AddProxyDeConfiance().BuildServiceProvider();
        var middleware = new ForwardedHeadersMiddleware(
            _ => Task.CompletedTask,
            NullLoggerFactory.Instance,
            services.GetRequiredService<IOptions<ForwardedHeadersOptions>>());
        await middleware.Invoke(context);
    }

    [Theory]
    [InlineData("10.0.1.5")]
    [InlineData("172.18.0.3")]
    [InlineData("192.168.32.2")]
    [InlineData("::ffff:172.18.0.3")] // forme vue par Kestrel quand il écoute sur http://+:8080
    public async Task AdresseVisiteur_DerriereLeProxy_RetientLeDernierSautEtLeSchema(string adresseDuProxy)
    {
        // Arrange — le premier saut est inventé par le client, le dernier est ajouté par nginx-proxy.
        var context = new DefaultHttpContext();

        // Act
        await AppliquerAsync(context, adresseDuProxy, "198.51.100.200, 203.0.113.7", "https");

        // Assert
        Assert.Equal("203.0.113.7", context.AdresseVisiteur());
        Assert.True(context.Request.IsHttps);
    }

    [Theory]
    [InlineData("198.51.100.9")]
    [InlineData("172.32.0.1")] // juste après 172.16.0.0/12 : adresse publique
    public async Task AdresseVisiteur_ConnexionDirecteDepuisUneAdressePublique_IgnoreLesEnTetes(string adresse)
    {
        var context = new DefaultHttpContext();

        await AppliquerAsync(context, adresse, "203.0.113.7", "https");

        Assert.Equal(adresse, context.AdresseVisiteur());
        Assert.False(context.Request.IsHttps);
    }

    [Fact]
    public async Task AdresseVisiteur_SansEnTete_EstCelleDeLaConnexion()
    {
        var context = new DefaultHttpContext();

        await AppliquerAsync(context, "172.18.0.3", forwardedFor: null);

        Assert.Equal("172.18.0.3", context.AdresseVisiteur());
    }

    [Fact]
    public void AdresseVisiteur_SansAdresseDeConnexion_EstInconnue()
        => Assert.Equal("inconnue", new DefaultHttpContext().AdresseVisiteur());
}
