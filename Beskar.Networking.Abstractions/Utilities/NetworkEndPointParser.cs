using System.Globalization;
using System.Net;
using System.Net.Sockets;
using Beskar.Networking.Abstractions.Enums;

namespace Beskar.Networking.Abstractions.Utilities;

/// <summary>
/// Parses and validates host/port pairs and absolute URIs into <see cref="EndPoint"/> and <see cref="ParsedNetworkUri"/> targets.
/// </summary>
public static class NetworkEndPointParser
{
   private static readonly IdnMapping IdnMapper = new();

   /// <summary>Creates an <see cref="IPEndPoint"/> for IP literals or a <see cref="DnsEndPoint"/> for hostnames.</summary>
   public static EndPoint Create(string host, int port)
   {
      ArgumentException.ThrowIfNullOrWhiteSpace(host);
      ArgumentOutOfRangeException.ThrowIfLessThan(port, 1);
      ArgumentOutOfRangeException.ThrowIfGreaterThan(port, 65535);

      ValidateNoControlOrWhitespace(host, nameof(host));

      var isBracketed = host.Length >= 2 && host[0] == '[' && host[^1] == ']';
      var candidate = isBracketed ? host[1..^1] : host;

      if (IPAddress.TryParse(candidate, out var ipAddress))
      {
         if (isBracketed && ipAddress.AddressFamily != AddressFamily.InterNetworkV6)
         {
            throw new ArgumentException($"Bracketed host literal '{host}' must be an IPv6 address.", nameof(host));
         }

         return new IPEndPoint(ipAddress, port);
      }

      if (host.IndexOfAny(['/', '\\', '?', '#', '@', ':', '[', ']']) >= 0)
      {
         throw new ArgumentException($"Invalid host name '{host}'.", nameof(host));
      }

      string asciiHost;
      try
      {
         asciiHost = IdnMapper.GetAscii(host);
      }
      catch (ArgumentException ex)
      {
         throw new ArgumentException($"Invalid host name '{host}'.", nameof(host), ex);
      }

      if (string.IsNullOrEmpty(asciiHost) || Uri.CheckHostName(asciiHost) == UriHostNameType.Unknown)
      {
         throw new ArgumentException($"Invalid host name '{host}'.", nameof(host));
      }

      return new DnsEndPoint(asciiHost, port);
   }

   /// <summary>Parses a string into an absolute <see cref="Uri"/>.</summary>
   public static Uri ParseAbsoluteUri(string uri)
   {
      ArgumentException.ThrowIfNullOrWhiteSpace(uri);

      if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed))
      {
         throw new ArgumentException($"Invalid absolute URI '{uri}'.", nameof(uri));
      }

      return parsed;
   }

   /// <summary>Parses and validates an absolute <see cref="Uri"/> into a <see cref="ParsedNetworkUri"/>.</summary>
   public static ParsedNetworkUri ParseUri(Uri uri, TransportKind? expectedTransport = null)
   {
      ArgumentNullException.ThrowIfNull(uri);

      if (!uri.IsAbsoluteUri)
      {
         throw new ArgumentException("Connection URI must be an absolute URI.", nameof(uri));
      }

      var scheme = uri.Scheme.ToLowerInvariant();
      var (defaultPort, useTls, allowedTransport) = ResolveScheme(scheme, nameof(uri));

      if (expectedTransport.HasValue && !IsSchemeCompatibleWithTransport(scheme, expectedTransport.Value, allowedTransport))
      {
         throw new ArgumentException(
            $"URI scheme '{scheme}' is not compatible with transport '{expectedTransport.Value}'.",
            nameof(uri));
      }

      if (string.IsNullOrWhiteSpace(uri.Host))
      {
         throw new ArgumentException("Connection URI must specify a valid host.", nameof(uri));
      }

      var rawHost = uri.IdnHost;
      if (string.IsNullOrWhiteSpace(rawHost))
      {
         throw new ArgumentException("Connection URI must specify a valid host.", nameof(uri));
      }

      var port = uri.Port > 0
         ? uri.Port
         : defaultPort ?? throw new ArgumentException(
            $"URI with scheme '{scheme}' must specify an explicit port.",
            nameof(uri));

      ArgumentOutOfRangeException.ThrowIfLessThan(port, 1, nameof(uri));
      ArgumentOutOfRangeException.ThrowIfGreaterThan(port, 65535, nameof(uri));

      var endPoint = Create(rawHost, port);
      var normalizedHost = endPoint switch
      {
         DnsEndPoint dns => dns.Host,
         IPEndPoint ip => ip.Address.ToString(),
         _ => rawHost
      };

      var pathAndQuery = string.IsNullOrEmpty(uri.PathAndQuery) ? "/" : uri.PathAndQuery;
      ValidateHeaderValueSafe(pathAndQuery, nameof(uri));

      return new ParsedNetworkUri(
         endPoint,
         scheme,
         normalizedHost,
         port,
         pathAndQuery,
         useTls);
   }

   /// <summary>Formats an <see cref="EndPoint"/> into an RFC-compliant HTTP/WebSocket Host header value.</summary>
   public static string FormatHostHeader(EndPoint endPoint, int? defaultPort = null)
   {
      ArgumentNullException.ThrowIfNull(endPoint);

      string hostHeader;
      switch (endPoint)
      {
         case DnsEndPoint dns:
         {
            ValidateHeaderValueSafe(dns.Host, nameof(endPoint));
            var formattedHost = dns.Host.Contains(':') && !(dns.Host.StartsWith('[') && dns.Host.EndsWith(']'))
               ? $"[{dns.Host}]"
               : dns.Host;
            hostHeader = defaultPort.HasValue && dns.Port == defaultPort.Value
               ? formattedHost
               : string.Create(CultureInfo.InvariantCulture, $"{formattedHost}:{dns.Port}");
            break;
         }
         case IPEndPoint ip:
         {
            var addressText = ip.AddressFamily == AddressFamily.InterNetworkV6
               ? $"[{ip.Address}]"
               : ip.Address.ToString();
            hostHeader = defaultPort.HasValue && ip.Port == defaultPort.Value
               ? addressText
               : string.Create(CultureInfo.InvariantCulture, $"{addressText}:{ip.Port}");
            break;
         }
         default:
         {
            hostHeader = endPoint.ToString() ?? "localhost";
            ValidateHeaderValueSafe(hostHeader, nameof(endPoint));
            break;
         }
      }

      return hostHeader;
   }

   /// <summary>Validates that a header or request-line value contains no CR, LF, or ASCII control characters.</summary>
   public static void ValidateHeaderValueSafe(string value, string paramName)
   {
      for (var i = 0; i < value.Length; i++)
      {
         var c = value[i];
         if (c < 0x20 || c == 0x7F)
         {
            throw new ArgumentException("Value contains invalid control characters.", paramName);
         }
      }
   }

   private static void ValidateNoControlOrWhitespace(string value, string paramName)
   {
      for (var i = 0; i < value.Length; i++)
      {
         var c = value[i];
         if (c <= 0x20 || c == 0x7F || char.IsWhiteSpace(c))
         {
            throw new ArgumentException("Host contains invalid whitespace or control characters.", paramName);
         }
      }
   }

   private static (int? DefaultPort, bool UseTls, TransportKind PrimaryTransport) ResolveScheme(
      string scheme,
      string paramName)
   {
      return scheme switch
      {
         "ws" => (80, false, TransportKind.WebSocket),
         "wss" => (443, true, TransportKind.WebSocket),
         "mqtt" => (1883, false, TransportKind.Tcp),
         "mqtts" => (8883, true, TransportKind.Tcp),
         "tcp" => (null, false, TransportKind.Tcp),
         "tls" or "ssl" or "tcps" => (null, true, TransportKind.Tcp),
         "quic" => (null, true, TransportKind.Quic),
         "udp" => (null, false, TransportKind.Udp),
         _ => throw new ArgumentException($"Unsupported connection URI scheme '{scheme}'.", paramName)
      };
   }

   private static bool IsSchemeCompatibleWithTransport(
      string scheme,
      TransportKind expectedTransport,
      TransportKind primaryTransport)
   {
      return expectedTransport == primaryTransport && scheme is not "";
   }
}
