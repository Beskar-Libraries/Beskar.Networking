using System.Net;

namespace Beskar.Networking.Abstractions.Utilities;

/// <summary>
/// Represents a validated network connection target parsed from an absolute URI.
/// </summary>
/// <param name="EndPoint">The resolved <see cref="IPEndPoint"/> or <see cref="DnsEndPoint"/>.</param>
/// <param name="Scheme">The normalized lowercase URI scheme.</param>
/// <param name="Host">The normalized ASCII/IDN hostname or unbracketed IP address.</param>
/// <param name="Port">The resolved remote port in range 1..65535.</param>
/// <param name="PathAndQuery">The validated request path and query (defaults to "/").</param>
/// <param name="UseTls">Whether the URI scheme requires TLS encryption.</param>
public readonly record struct ParsedNetworkUri(
   EndPoint EndPoint,
   string Scheme,
   string Host,
   int Port,
   string PathAndQuery,
   bool UseTls);
