using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using IPNetwork = Microsoft.AspNetCore.HttpOverrides.IPNetwork;

namespace Web_GestCom.Auth;

/// <summary>
/// En production, nginx-proxy termine le TLS et appelle l'application en HTTP sur le réseau Docker :
/// le schéma et l'adresse du visiteur n'arrivent que par X-Forwarded-Proto et X-Forwarded-For. Ces
/// en-têtes ne sont lus que si la connexion vient d'un réseau privé, et un seul saut est retenu (le
/// dernier, ajouté par nginx-proxy) : les précédents sont fournis par le client.
/// </summary>
public static class ProxyDeConfiance
{
    public static IServiceCollection AddProxyDeConfiance(this IServiceCollection services)
        => services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;

            // Les valeurs par défaut (boucle locale) sont retirées : seuls les réseaux privés restent.
            options.KnownProxies.Clear();
            options.KnownNetworks.Clear();
            options.KnownNetworks.Add(new IPNetwork(IPAddress.Parse("10.0.0.0"), 8));
            options.KnownNetworks.Add(new IPNetwork(IPAddress.Parse("172.16.0.0"), 12));
            options.KnownNetworks.Add(new IPNetwork(IPAddress.Parse("192.168.0.0"), 16));
        });

    /// <summary>
    /// Adresse du visiteur, telle que corrigée par <c>UseForwardedHeaders</c>. Ne jamais relire
    /// X-Forwarded-For dans une page : c'est le seul endroit qui décide de l'adresse retenue.
    /// </summary>
    public static string AdresseVisiteur(this HttpContext context)
        => context.Connection.RemoteIpAddress?.ToString() ?? "inconnue";
}
