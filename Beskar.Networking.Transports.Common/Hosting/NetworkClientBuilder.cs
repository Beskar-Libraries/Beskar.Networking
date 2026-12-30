using System.Net;
using Beskar.Memory.Results;
using Beskar.Networking.Abstractions.Errors;
using Beskar.Networking.Abstractions.Interfaces;
using Beskar.Networking.Abstractions.Utilities;

namespace Beskar.Networking.Transports.Common.Hosting;

/// <summary>
/// Fluent builder for connecting a configured transport client to a target endpoint or URI.
/// </summary>
public sealed class NetworkClientBuilder
{
   private Func<EndPoint, CancellationToken, ValueTask<Result<INetworkSession, NetworkCodeError>>>? _connector;
   private Func<Uri, CancellationToken, ValueTask<Result<INetworkSession, NetworkCodeError>>>? _uriConnector;

   /// <summary>Creates a new <see cref="NetworkClientBuilder"/>.</summary>
   public static NetworkClientBuilder Create()
   {
      return new NetworkClientBuilder();
   }

   /// <summary>Configures the connector delegate used for <see cref="EndPoint"/> connections.</summary>
   public NetworkClientBuilder UseConnector(
      Func<EndPoint, CancellationToken, ValueTask<Result<INetworkSession, NetworkCodeError>>> connector)
   {
      _connector = connector;
      return this;
   }

   /// <summary>Configures an optional URI-aware connector delegate used for <see cref="Uri"/> connections.</summary>
   public NetworkClientBuilder UseUriConnector(
      Func<Uri, CancellationToken, ValueTask<Result<INetworkSession, NetworkCodeError>>> uriConnector)
   {
      _uriConnector = uriConnector;
      return this;
   }

   /// <summary>Connects to the specified <see cref="EndPoint"/>.</summary>
   public async ValueTask<Result<INetworkSession, NetworkCodeError>> ConnectAsync(
      EndPoint endPoint, CancellationToken ct = default)
   {
      ArgumentNullException.ThrowIfNull(_connector);
      return await _connector(endPoint, ct);
   }

   /// <summary>Connects to the specified host name or IP literal and port.</summary>
   public ValueTask<Result<INetworkSession, NetworkCodeError>> ConnectAsync(
      string host, int port, CancellationToken ct = default)
   {
      var endPoint = NetworkEndPointParser.Create(host, port);
      return ConnectAsync(endPoint, ct);
   }

   /// <summary>Connects to the remote endpoint described by an absolute <see cref="Uri"/>.</summary>
   public async ValueTask<Result<INetworkSession, NetworkCodeError>> ConnectAsync(
      Uri uri, CancellationToken ct = default)
   {
      ArgumentNullException.ThrowIfNull(uri);

      if (_uriConnector is not null)
      {
         return await _uriConnector(uri, ct);
      }

      ArgumentNullException.ThrowIfNull(_connector);
      var parsed = NetworkEndPointParser.ParseUri(uri);
      return await _connector(parsed.EndPoint, ct);
   }

   /// <summary>Connects to the remote endpoint described by an absolute URI string.</summary>
   public ValueTask<Result<INetworkSession, NetworkCodeError>> ConnectAsync(
      string uri, CancellationToken ct = default)
   {
      var parsedUri = NetworkEndPointParser.ParseAbsoluteUri(uri);
      return ConnectAsync(parsedUri, ct);
   }
}
