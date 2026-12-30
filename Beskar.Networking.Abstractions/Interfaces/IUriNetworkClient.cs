using Beskar.Memory.Results;
using Beskar.Networking.Abstractions.Errors;

namespace Beskar.Networking.Abstractions.Interfaces;

/// <summary>
/// Represents a network client that natively supports URI-based connections
/// such as WebSocket request paths and scheme-driven TLS negotiation.
/// </summary>
public interface IUriNetworkClient : INetworkClient
{
   /// <summary>Tries to connect to a remote endpoint described by an absolute <see cref="Uri"/>.</summary>
   public ValueTask<Result<INetworkSession, NetworkCodeError>> ConnectAsync(
      Uri uri, CancellationToken ct = default);
}
