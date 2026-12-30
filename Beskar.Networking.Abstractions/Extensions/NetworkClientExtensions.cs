using Beskar.Memory.Results;
using Beskar.Networking.Abstractions.Errors;
using Beskar.Networking.Abstractions.Interfaces;
using Beskar.Networking.Abstractions.Utilities;

namespace Beskar.Networking.Abstractions.Extensions;

/// <summary>
/// Provides hostname/port and URI connection overloads for <see cref="INetworkClient"/>.
/// </summary>
public static class NetworkClientExtensions
{
   /// <param name="client">The network client to connect.</param>
   extension(INetworkClient client)
   {
      /// <summary>Connects to the specified host name or IP literal and port.</summary>
      public ValueTask<Result<INetworkSession, NetworkCodeError>> ConnectAsync(
         string host,
         int port,
         CancellationToken ct = default)
      {
         ArgumentNullException.ThrowIfNull(client);

         var endPoint = NetworkEndPointParser.Create(host, port);
         return client.ConnectAsync(endPoint, ct);
      }

      /// <summary>Connects to the remote endpoint described by an absolute <see cref="Uri"/>.</summary>
      public ValueTask<Result<INetworkSession, NetworkCodeError>> ConnectAsync(
         Uri uri,
         CancellationToken ct = default)
      {
         ArgumentNullException.ThrowIfNull(client);
         ArgumentNullException.ThrowIfNull(uri);

         if (client is IUriNetworkClient uriClient)
         {
            return uriClient.ConnectAsync(uri, ct);
         }

         var parsed = NetworkEndPointParser.ParseUri(uri, client.Transport);
         return client.ConnectAsync(parsed.EndPoint, ct);
      }

      /// <summary>Connects to the remote endpoint described by an absolute URI string.</summary>
      public ValueTask<Result<INetworkSession, NetworkCodeError>> ConnectAsync(
         string uri,
         CancellationToken ct = default)
      {
         ArgumentNullException.ThrowIfNull(client);

         var parsedUri = NetworkEndPointParser.ParseAbsoluteUri(uri);
         return client.ConnectAsync(parsedUri, ct);
      }
   }
}
