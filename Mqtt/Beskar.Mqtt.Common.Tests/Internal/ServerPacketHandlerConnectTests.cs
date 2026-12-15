using System.Buffers;
using System.IO.Pipelines;
using System.Net;
using System.Net.Sockets;
using Beskar.Memory.Results;
using Beskar.Mqtt.Common.Builders.Connecting;
using Beskar.Mqtt.Protocol.Enums;
using Beskar.Mqtt.Protocol.Packets;
using Beskar.Mqtt.Server;
using Beskar.Mqtt.Server.Handlers;
using Beskar.Mqtt.Server.Internal;
using Beskar.Mqtt.Server.Options;
using Beskar.Networking.Abstractions.Enums;
using Beskar.Networking.Abstractions.Errors;
using Beskar.Networking.Abstractions.Interfaces;
using Beskar.Networking.Abstractions.Models;
using Beskar.Networking.Abstractions.Threading;

namespace Beskar.Mqtt.Common.Tests.Internal;

public class ServerPacketHandlerConnectTests
{
   [Test]
   public async Task ExecuteConnect_WithCustomNonIpRemoteAddress_ShouldNotThrowInvalidCastException()
   {
      var remoteAddress = new CustomNonIpEndPoint("memory://client-1");
      var (_, client, handler, stream) = SetupEnvironment(remoteAddress);

      var packet = new ConnectPacket
      {
         IsCleanSession = true,
         KeepAliveInterval = 60,
         ClientIdUtf8Bytes = new ReadOnlySequence<byte>("non-ip-client"u8.ToArray()),
         UsernameUtf8Bytes = ReadOnlySequence<byte>.Empty,
         PasswordBytes = ReadOnlySequence<byte>.Empty,
         PropertiesBytes = ReadOnlySequence<byte>.Empty,
         HasWill = false,
         WillTopicUtf8Bytes = ReadOnlySequence<byte>.Empty,
         WillMessageBytes = ReadOnlySequence<byte>.Empty,
         WillPropertiesBytes = ReadOnlySequence<byte>.Empty
      };

      await handler.ExecuteAsync(stream, in packet);

      var received = await client.ReceiveControlPacketAsync("CONNECT");
      await Assert.That(received).IsTypeOf<ConnectOptions>();

      var connectOptions = (ConnectOptions)received!;
      await Assert.That(connectOptions.EndPoint).IsEqualTo(remoteAddress);
   }

   [Test]
   public async Task ExecuteConnect_WithUnixDomainSocketRemoteAddress_ShouldNotThrowInvalidCastException()
   {
      var remoteAddress = new UnixDomainSocketEndPoint("/tmp/beskar-mqtt-test.sock");
      var (_, client, handler, stream) = SetupEnvironment(remoteAddress);

      var packet = new ConnectPacket
      {
         IsCleanSession = true,
         KeepAliveInterval = 30,
         ClientIdUtf8Bytes = new ReadOnlySequence<byte>("uds-client"u8.ToArray()),
         UsernameUtf8Bytes = ReadOnlySequence<byte>.Empty,
         PasswordBytes = ReadOnlySequence<byte>.Empty,
         PropertiesBytes = ReadOnlySequence<byte>.Empty,
         HasWill = false,
         WillTopicUtf8Bytes = ReadOnlySequence<byte>.Empty,
         WillMessageBytes = ReadOnlySequence<byte>.Empty,
         WillPropertiesBytes = ReadOnlySequence<byte>.Empty
      };

      await handler.ExecuteAsync(stream, in packet);

      var received = await client.ReceiveControlPacketAsync("CONNECT");
      await Assert.That(received).IsTypeOf<ConnectOptions>();

      var connectOptions = (ConnectOptions)received!;
      await Assert.That(connectOptions.EndPoint).IsEqualTo(remoteAddress);
   }

   [Test]
   public async Task ExecuteConnect_WithIpRemoteAddress_ShouldPreserveIpEndPoint()
   {
      var remoteAddress = new IPEndPoint(IPAddress.Loopback, 12345);
      var (_, client, handler, stream) = SetupEnvironment(remoteAddress);

      var packet = new ConnectPacket
      {
         IsCleanSession = true,
         KeepAliveInterval = 60,
         ClientIdUtf8Bytes = new ReadOnlySequence<byte>("ip-client"u8.ToArray()),
         UsernameUtf8Bytes = ReadOnlySequence<byte>.Empty,
         PasswordBytes = ReadOnlySequence<byte>.Empty,
         PropertiesBytes = ReadOnlySequence<byte>.Empty,
         HasWill = false,
         WillTopicUtf8Bytes = ReadOnlySequence<byte>.Empty,
         WillMessageBytes = ReadOnlySequence<byte>.Empty,
         WillPropertiesBytes = ReadOnlySequence<byte>.Empty
      };

      await handler.ExecuteAsync(stream, in packet);

      var received = await client.ReceiveControlPacketAsync("CONNECT");
      await Assert.That(received).IsTypeOf<ConnectOptions>();

      var connectOptions = (ConnectOptions)received!;
      await Assert.That(connectOptions.EndPoint).IsEqualTo(remoteAddress);
   }

   private static (MqttServer, MqttServerClient, ServerPacketHandler, StubNetworkStream) SetupEnvironment(
      EndPoint remoteAddress)
   {
      var options = new MqttServerOptions();
      var server = new MqttServer([], options);
      var session = new StubNetworkSession(remoteAddress);
      var stream = new StubNetworkStream(session);
      var connContext = new NetworkServerConnectionContext(new StubNetworkListener(remoteAddress), session);
      var streamContext = new NetworkServerStreamContext(connContext, stream);

      var client = new MqttServerClient();
      client.Initialize(streamContext, options);

      var handler = new ServerPacketHandler();
      handler.Initialize(server, client);

      return (server, client, handler, stream);
   }

   private sealed class CustomNonIpEndPoint(string name) : EndPoint
   {
      public string Name { get; } = name;
      public override string ToString() => Name;
      public override bool Equals(object? obj) => obj is CustomNonIpEndPoint other && other.Name == Name;
      public override int GetHashCode() => Name.GetHashCode(StringComparison.Ordinal);
   }

   private sealed class StubNetworkListener(EndPoint localAddress) : INetworkListener
   {
      public EndPoint LocalAddress { get; } = localAddress;
      public TransportKind Transport => TransportKind.Memory;
      public bool IsBound => true;
      public NetworkListenerStats Stats => default;

      public ValueTask<VoidResult<NetworkCodeError>> BindAsync(CancellationToken ct = default)
         => ValueTask.FromResult<VoidResult<NetworkCodeError>>(true);

      public ValueTask<VoidResult<NetworkCodeError>> UnbindAsync(CancellationToken ct = default)
         => ValueTask.FromResult<VoidResult<NetworkCodeError>>(true);

      public ValueTask<Result<INetworkSession, NetworkCodeError>> AcceptSessionAsync(CancellationToken ct = default)
         => throw new NotImplementedException();

      public ValueTask DisposeAsync() => ValueTask.CompletedTask;
   }

   private sealed class StubNetworkSession(EndPoint remoteAddress) : INetworkSession
   {
      public Guid Id { get; } = Guid.NewGuid();
      public EndPoint RemoteAddress { get; } = remoteAddress;
      public EndPoint LocalAddress { get; } = remoteAddress;
      public bool IsSupportingMultiplexing => false;
      public bool IsSupportingUnidirectional => false;
      public CancellationToken SessionClosedToken => CancellationToken.None;
      public INetworkPropertyStore Properties { get; } = new NetworkPropertyStore();
      public NetworkStats Stats => default;
      public DateTimeOffset CreatedAt { get; } = DateTimeOffset.UtcNow;
      public TransportKind Transport => TransportKind.Memory;
      public NetworkSecurityInfo SecurityInfo => new(IsEncrypted: false);
      public NetworkSessionStats SessionStats => default;
      public IReadOnlyCollection<INetworkStream> ActiveStreams => Array.Empty<INetworkStream>();

      public ValueTask<Result<INetworkStream, NetworkCodeError>> AcceptStreamAsync(CancellationToken ct = default)
         => throw new NotImplementedException();

      public ValueTask<Result<INetworkStream, NetworkCodeError>> OpenStreamAsync(
         NetworkStreamDirection direction = NetworkStreamDirection.Bidirectional, CancellationToken ct = default)
         => throw new NotImplementedException();

      public ValueTask DisposeAsync() => ValueTask.CompletedTask;
   }

   private sealed class StubDuplexPipe(PipeReader reader, PipeWriter writer) : IDuplexPipe
   {
      public PipeReader Input { get; } = reader;
      public PipeWriter Output { get; } = writer;
   }

   private sealed class StubNetworkStream(INetworkSession session) : INetworkStream
   {
      private readonly AsyncLock _lock = new();
      private readonly Pipe _pipe = new();
      public long StreamId => 1;
      public INetworkSession Session { get; } = session;
      public NetworkStreamDirection Direction => NetworkStreamDirection.Bidirectional;
      public IDuplexPipe Transport => new StubDuplexPipe(_pipe.Reader, _pipe.Writer);
      public NetworkStats Stats { get; set; }
      public DateTimeOffset CreatedAt { get; } = DateTimeOffset.UtcNow;

      public ValueTask<LockReleaser> AcquireWriterLock(CancellationToken cancellationToken = default)
         => _lock.LockAsync(cancellationToken);

      public ValueTask DisposeAsync() => ValueTask.CompletedTask;
   }
}
