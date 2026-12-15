using System.Buffers;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Beskar.Mqtt.Client;
using Beskar.Mqtt.Common.Builders.Connecting;
using Beskar.Mqtt.Common.Builders.Disconnecting;
using Beskar.Mqtt.Common.Builders.Publishing;
using Beskar.Mqtt.Common.Builders.Subscribing;
using Beskar.Mqtt.Common.Encoders.Version5;
using Beskar.Mqtt.Protocol.Enums;
using Beskar.Mqtt.Server;
using Beskar.Networking.Abstractions.Enums;
using Beskar.Networking.Abstractions.Interfaces;
using Beskar.Networking.Transports.Memory;
using Beskar.Networking.Transports.Memory.Extensions;
using Beskar.Networking.Transports.NamedPipes;
using Beskar.Networking.Transports.NamedPipes.Extensions;
using Beskar.Networking.Transports.Uds;
using Beskar.Networking.Transports.Uds.Extensions;

namespace Beskar.Mqtt.Integration.Tests;

[NotInParallel]
public class MqttNonIpTransportTests
{
   [Test]
   [Timeout(10_000)]
   public async Task MqttServer_MemoryTransport_RawConnect_ShouldCompleteHandshakeAndPreserveMemoryEndPoint(
      CancellationToken ct)
   {
      var address = $"mqtt-memory-raw-{Guid.NewGuid():N}";
      var serverEndPoint = new MemoryEndPoint(address);

      await using var server = MqttServerFactory.CreateBuilder()
         .UseMemory(serverEndPoint)
         .WithDefaultClientIdGenerator()
         .Build();

      var interceptedEndPointTcs = new TaskCompletionSource<(EndPoint OptionEndPoint, EndPoint SessionRemote)>(
         TaskCreationOptions.RunContinuationsAsynchronously);
      server.Events.OnConnectIntercept.Add((ctx, _) =>
      {
         interceptedEndPointTcs.TrySetResult((ctx.ConnectOptions.EndPoint, ctx.NetworkSession.RemoteAddress));
      });

      var startRes = await server.StartAsync();
      await Assert.That(startRes.Failed).IsFalse();

      try
      {
         await using var rawClient = new MemoryNetworkClient(new MemoryTransportOptions());
         await VerifyRawConnectHandshakeAsync(rawClient, serverEndPoint, "mem-raw-client", ct);

         var (optionEndPoint, sessionRemote) = await interceptedEndPointTcs.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
         await Assert.That(optionEndPoint).IsTypeOf<MemoryEndPoint>();
         await Assert.That(optionEndPoint).IsEqualTo(sessionRemote);
      }
      finally
      {
         await server.StopAsync();
      }
   }

   [Test]
   [Timeout(10_000)]
   public async Task MqttServer_NamedPipesTransport_RawConnect_ShouldCompleteHandshakeAndPreserveNamedPipeEndPoint(
      CancellationToken ct)
   {
      var pipeName = $"beskar-mqtt-pipe-raw-{Guid.NewGuid():N}";
      var serverEndPoint = new NamedPipeEndPoint(pipeName);

      await using var server = MqttServerFactory.CreateBuilder()
         .UseNamedPipes(serverEndPoint)
         .WithDefaultClientIdGenerator()
         .Build();

      var interceptedEndPointTcs = new TaskCompletionSource<(EndPoint OptionEndPoint, EndPoint SessionRemote)>(
         TaskCreationOptions.RunContinuationsAsynchronously);
      server.Events.OnConnectIntercept.Add((ctx, _) =>
      {
         interceptedEndPointTcs.TrySetResult((ctx.ConnectOptions.EndPoint, ctx.NetworkSession.RemoteAddress));
      });

      var startRes = await server.StartAsync();
      await Assert.That(startRes.Failed).IsFalse();

      try
      {
         await using var rawClient = new NamedPipeNetworkClient(new NamedPipeTransportOptions());
         await VerifyRawConnectHandshakeAsync(rawClient, serverEndPoint, "pipe-raw-client", ct);

         var (optionEndPoint, sessionRemote) = await interceptedEndPointTcs.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
         await Assert.That(optionEndPoint).IsTypeOf<NamedPipeEndPoint>();
         await Assert.That(optionEndPoint).IsEqualTo(sessionRemote);
         await Assert.That(((NamedPipeEndPoint)optionEndPoint).PipeName).IsEqualTo(pipeName);
      }
      finally
      {
         await server.StopAsync();
      }
   }

   [Test]
   [Timeout(10_000)]
   public async Task MqttServer_UdsTransport_RawConnect_ShouldCompleteHandshakeAndPreserveUnixDomainSocketEndPoint(
      CancellationToken ct)
   {
      var socketPath = Path.Combine(Path.GetTempPath(), $"beskar-mqtt-uds-raw-{Guid.NewGuid():N}.sock");
      var serverEndPoint = new UnixDomainSocketEndPoint(socketPath);

      await using var server = MqttServerFactory.CreateBuilder()
         .UseUds(serverEndPoint)
         .WithDefaultClientIdGenerator()
         .Build();

      var interceptedEndPointTcs = new TaskCompletionSource<(EndPoint OptionEndPoint, EndPoint SessionRemote)>(
         TaskCreationOptions.RunContinuationsAsynchronously);
      server.Events.OnConnectIntercept.Add((ctx, _) =>
      {
         interceptedEndPointTcs.TrySetResult((ctx.ConnectOptions.EndPoint, ctx.NetworkSession.RemoteAddress));
      });

      var startRes = await server.StartAsync();
      await Assert.That(startRes.Failed).IsFalse();

      try
      {
         await using var rawClient = new UdsNetworkClient(new UdsTransportOptions());
         await VerifyRawConnectHandshakeAsync(rawClient, serverEndPoint, "uds-raw-client", ct);

         var (optionEndPoint, sessionRemote) = await interceptedEndPointTcs.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
         await Assert.That(optionEndPoint).IsTypeOf<UnixDomainSocketEndPoint>();
         await Assert.That(optionEndPoint).IsEqualTo(sessionRemote);
      }
      finally
      {
         await server.StopAsync();
         if (File.Exists(socketPath))
         {
            File.Delete(socketPath);
         }
      }
   }

   [Test]
   [Arguments(MqttProtocolVersion.V50, QualityOfServiceType.AtMostOnce)]
   [Arguments(MqttProtocolVersion.V50, QualityOfServiceType.AtLeastOnce)]
   [Arguments(MqttProtocolVersion.V50, QualityOfServiceType.ExactlyOnce)]
   [Arguments(MqttProtocolVersion.V311, QualityOfServiceType.AtLeastOnce)]
   [Timeout(10_000)]
   public async Task MqttClientAndServer_MemoryTransport_PublishAndSubscribe_ShouldWorkNatively(
      MqttProtocolVersion protocolVersion,
      QualityOfServiceType qos,
      CancellationToken ct)
   {
      var address = $"mqtt-memory-e2e-{Guid.NewGuid():N}";
      var serverEndPoint = new MemoryEndPoint(address);

      await using var server = MqttServerFactory.CreateBuilder()
         .UseMemory(serverEndPoint)
         .WithDefaultClientIdGenerator()
         .Build();

      var interceptedCount = 0;
      server.Events.OnConnectIntercept.Add((ctx, _) =>
      {
         if (ctx.ConnectOptions.EndPoint is MemoryEndPoint)
         {
            Interlocked.Increment(ref interceptedCount);
         }
      });

      var startRes = await server.StartAsync();
      await Assert.That(startRes.Failed).IsFalse();

      try
      {
         await using var sub = MqttClientFactory.Create(new MemoryNetworkClient(new MemoryTransportOptions()));
         await using var pub = MqttClientFactory.Create(new MemoryNetworkClient(new MemoryTransportOptions()));

         var receivedTcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
         sub.AddMessageReceiveHandler((ctx, _) =>
         {
            receivedTcs.TrySetResult(Encoding.UTF8.GetString(ctx.Message.Payload.Span));
            return ValueTask.CompletedTask;
         });

         var subConn = await sub.ConnectAsync(ConnectOptions.Create(serverEndPoint)
            .WithProtocolVersion(protocolVersion)
            .WithClientId($"mem-sub-{protocolVersion}-{qos}")
            .Build(), ct);
         var pubConn = await pub.ConnectAsync(ConnectOptions.Create(serverEndPoint)
            .WithProtocolVersion(protocolVersion)
            .WithClientId($"mem-pub-{protocolVersion}-{qos}")
            .Build(), ct);

         await Assert.That(subConn.Failed).IsFalse();
         await Assert.That(pubConn.Failed).IsFalse();
         await Assert.That(Volatile.Read(ref interceptedCount)).IsEqualTo(2);

         var subRes = await sub.SubscribeAsync(SubscribeOptions.Create()
            .WithTopicFilter("memory/test/topic", qos)
            .Build(), ct);
         await Assert.That(subRes.Failed).IsFalse();

         var expectedPayload = $"hello-memory-{protocolVersion}-{qos}";
         var pubRes = await pub.PublishAsync(PublishOptions.Create()
            .WithTopic("memory/test/topic")
            .WithPayload(expectedPayload)
            .WithQualityOfService(qos)
            .Build(), ct);
         await Assert.That(pubRes.Failed).IsFalse();

         var received = await receivedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
         await Assert.That(received).IsEqualTo(expectedPayload);

         await sub.DisconnectAsync(new DisconnectOptions(), ct);
         await pub.DisconnectAsync(new DisconnectOptions(), ct);
      }
      finally
      {
         await server.StopAsync();
      }
   }

   [Test]
   [Timeout(10_000)]
   public async Task MqttClientAndServer_NamedPipesTransport_PublishAndSubscribe_ShouldWorkNatively(
      CancellationToken ct)
   {
      var pipeName = $"beskar-mqtt-pipe-e2e-{Guid.NewGuid():N}";
      var serverEndPoint = new NamedPipeEndPoint(pipeName);

      await using var server = MqttServerFactory.CreateBuilder()
         .UseNamedPipes(serverEndPoint)
         .WithDefaultClientIdGenerator()
         .Build();

      var interceptedCount = 0;
      server.Events.OnConnectIntercept.Add((ctx, _) =>
      {
         if (ctx.ConnectOptions.EndPoint is NamedPipeEndPoint ep && ep.PipeName == pipeName)
         {
            Interlocked.Increment(ref interceptedCount);
         }
      });

      var startRes = await server.StartAsync();
      await Assert.That(startRes.Failed).IsFalse();

      try
      {
         await using var sub = MqttClientFactory.Create(new NamedPipeNetworkClient(new NamedPipeTransportOptions()));
         await using var pub = MqttClientFactory.Create(new NamedPipeNetworkClient(new NamedPipeTransportOptions()));

         var receivedTcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
         sub.AddMessageReceiveHandler((ctx, _) =>
         {
            receivedTcs.TrySetResult(Encoding.UTF8.GetString(ctx.Message.Payload.Span));
            return ValueTask.CompletedTask;
         });

         var subConn = await sub.ConnectAsync(ConnectOptions.Create(serverEndPoint)
            .WithClientId("pipe-sub")
            .Build(), ct);
         var pubConn = await pub.ConnectAsync(ConnectOptions.Create(serverEndPoint)
            .WithClientId("pipe-pub")
            .Build(), ct);

         await Assert.That(subConn.Failed).IsFalse();
         await Assert.That(pubConn.Failed).IsFalse();
         await Assert.That(Volatile.Read(ref interceptedCount)).IsEqualTo(2);

         var subRes = await sub.SubscribeAsync(SubscribeOptions.Create()
            .WithTopicFilter("pipes/test/topic", QualityOfServiceType.AtLeastOnce)
            .Build(), ct);
         await Assert.That(subRes.Failed).IsFalse();

         var pubRes = await pub.PublishAsync(PublishOptions.Create()
            .WithTopic("pipes/test/topic")
            .WithPayload("hello-named-pipes")
            .WithQualityOfService(QualityOfServiceType.AtLeastOnce)
            .Build(), ct);
         await Assert.That(pubRes.Failed).IsFalse();

         var received = await receivedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
         await Assert.That(received).IsEqualTo("hello-named-pipes");

         await sub.DisconnectAsync(new DisconnectOptions(), ct);
         await pub.DisconnectAsync(new DisconnectOptions(), ct);
      }
      finally
      {
         await server.StopAsync();
      }
   }

   [Test]
   [Timeout(10_000)]
   public async Task MqttClientAndServer_UdsTransport_PublishAndSubscribe_ShouldWorkNatively(
      CancellationToken ct)
   {
      var socketPath = Path.Combine(Path.GetTempPath(), $"beskar-mqtt-uds-e2e-{Guid.NewGuid():N}.sock");
      var serverEndPoint = new UnixDomainSocketEndPoint(socketPath);

      await using var server = MqttServerFactory.CreateBuilder()
         .UseUds(serverEndPoint)
         .WithDefaultClientIdGenerator()
         .Build();

      var interceptedCount = 0;
      server.Events.OnConnectIntercept.Add((ctx, _) =>
      {
         if (ctx.ConnectOptions.EndPoint is UnixDomainSocketEndPoint)
         {
            Interlocked.Increment(ref interceptedCount);
         }
      });

      var startRes = await server.StartAsync();
      await Assert.That(startRes.Failed).IsFalse();

      try
      {
         await using var sub = MqttClientFactory.Create(new UdsNetworkClient(new UdsTransportOptions()));
         await using var pub = MqttClientFactory.Create(new UdsNetworkClient(new UdsTransportOptions()));

         var receivedTcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
         sub.AddMessageReceiveHandler((ctx, _) =>
         {
            receivedTcs.TrySetResult(Encoding.UTF8.GetString(ctx.Message.Payload.Span));
            return ValueTask.CompletedTask;
         });

         var subConn = await sub.ConnectAsync(ConnectOptions.Create(serverEndPoint)
            .WithClientId("uds-sub")
            .Build(), ct);
         var pubConn = await pub.ConnectAsync(ConnectOptions.Create(serverEndPoint)
            .WithClientId("uds-pub")
            .Build(), ct);

         await Assert.That(subConn.Failed).IsFalse();
         await Assert.That(pubConn.Failed).IsFalse();
         await Assert.That(Volatile.Read(ref interceptedCount)).IsEqualTo(2);

         var subRes = await sub.SubscribeAsync(SubscribeOptions.Create()
            .WithTopicFilter("uds/test/topic", QualityOfServiceType.AtLeastOnce)
            .Build(), ct);
         await Assert.That(subRes.Failed).IsFalse();

         var pubRes = await pub.PublishAsync(PublishOptions.Create()
            .WithTopic("uds/test/topic")
            .WithPayload("hello-uds")
            .WithQualityOfService(QualityOfServiceType.AtLeastOnce)
            .Build(), ct);
         await Assert.That(pubRes.Failed).IsFalse();

         var received = await receivedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
         await Assert.That(received).IsEqualTo("hello-uds");

         await sub.DisconnectAsync(new DisconnectOptions(), ct);
         await pub.DisconnectAsync(new DisconnectOptions(), ct);
      }
      finally
      {
         await server.StopAsync();
         if (File.Exists(socketPath))
         {
            File.Delete(socketPath);
         }
      }
   }

   private static async Task VerifyRawConnectHandshakeAsync(
      INetworkClient rawClient,
      EndPoint serverEndPoint,
      string clientId,
      CancellationToken ct)
   {
      var connectRes = await rawClient.ConnectAsync(serverEndPoint, ct);
      await Assert.That(connectRes.Failed).IsFalse();

      var streamRes = await connectRes.Success!.OpenStreamAsync(NetworkStreamDirection.Bidirectional, ct);
      await Assert.That(streamRes.Failed).IsFalse();

      var stream = streamRes.Success!;

      // Encode a valid MQTT v5.0 CONNECT packet
      var connectWriter = new ArrayBufferWriter<byte>();
      new PacketVersion5Encoder(connectWriter).WriteConnect(new ConnectOptionsBuilder(serverEndPoint)
         .WithProtocolVersion(MqttProtocolVersion.V50)
         .WithClientId(clientId)
         .WithCleanSession(true)
         .Build());

      await stream.Transport.Output.WriteAsync(connectWriter.WrittenMemory, ct);
      await stream.Transport.Output.FlushAsync(ct);

      // Read CONNACK from server
      var readResult = await stream.Transport.Input.ReadAsync(ct).AsTask().WaitAsync(TimeSpan.FromSeconds(5), ct);
      var receivedBytes = readResult.Buffer.ToArray();
      stream.Transport.Input.AdvanceTo(readResult.Buffer.End);

      await Assert.That(receivedBytes.Length).IsGreaterThanOrEqualTo(4);
      await Assert.That(receivedBytes[0] >> 4).IsEqualTo((int)MqttPacketType.ConnAck);
      await Assert.That(receivedBytes[3]).IsEqualTo((byte)ConnectReasonCode.Success);
   }
}
