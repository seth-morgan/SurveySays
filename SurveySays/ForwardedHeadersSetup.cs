using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace SurveySays;

/// <summary>
/// Builds forwarded-header options that trust only proxy addresses listed in configuration.
/// </summary>
public static class ForwardedHeadersSetup
{
    /// <summary>Configuration key for semicolon-separated proxy IPs. Environment variable: <c>ForwardedHeaders__KnownProxies</c>.</summary>
    public const string KnownProxiesKey = "ForwardedHeaders:KnownProxies";

    /// <summary>
    /// Trusts <c>X-Forwarded-For</c> and <c>X-Forwarded-Proto</c> only from configured proxies.
    /// An empty setting trusts no proxy, so a client cannot spoof HTTPS or the caller address.
    /// </summary>
    /// <param name="configuration">Host configuration that may list known proxy addresses.</param>
    /// <returns>Options ready for <c>UseForwardedHeaders</c>.</returns>
    public static ForwardedHeadersOptions CreateOptions(IConfiguration configuration)
    {
        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
        };

        // Framework defaults trust loopback. Clear them so only configured proxies are honored.
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();

        var configured = configuration[KnownProxiesKey];
        if (string.IsNullOrWhiteSpace(configured))
        {
            return options;
        }

        foreach (var part in configured.Split(
                     [';', ','],
                     StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!IPAddress.TryParse(part, out var address))
            {
                throw new InvalidOperationException(
                    $"{KnownProxiesKey} contains a value that is not an IP address.");
            }

            options.KnownProxies.Add(address);
        }

        return options;
    }
}
