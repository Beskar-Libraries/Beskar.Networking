using System.Globalization;
using System.Net;
using Beskar.Networking.Protocol.Frames;
using Beskar.Networking.Resilient.Client;
using Beskar.Networking.Resilient.Server;
using Beskar.Networking.Transports.Tcp;
using Beskar.Networking.Transports.Ws;

namespace Beskar.Networking.Protocol.Tests;

[NotInParallel]
public sealed class ResilientClientConnectionOverloadTests
{
   [Test]
   public async Task ResilientClientConnectAsyncHostAndPortOverTcpSucceeds()
   {
      var listener = new TcpNetworkListener(new IPEndPoint(IPAddress.Loopback, 0), new TcpTransportOptions());
      await using var server = ResilientServerFactory.CreateBuilder()
         .Use(listener)
         .Build();

      var startRes = await server.StartAsync();
      await Assert.That(startRes.Failed).IsFalse();

      var port = ((IPEndPoint)listener.LocalAddress).Port;

      await using var client = ResilientClientFactory.CreateTcp<BeskarPacket>();
      var connectRes = await client.ConnectAsync("127.0.0.1", port);

      await Assert.That(connectRes.Failed).IsFalse();
      await Assert.That(client.IsConnected).IsTrue();
   }

   [Test]
   public async Task ResilientClientConnectAsyncWsUriUsesUriPathAndReconnectsCleanly()
   {
      var wsServerOptions = new WsTransportOptions
      {
         Path = "/resilient-ws"
      };

      var listener = new WsNetworkListener(new IPEndPoint(IPAddress.Loopback, 0), wsServerOptions);
      await using var server = ResilientServerFactory.CreateBuilder()
         .Use(listener)
         .Build();

      var startRes = await server.StartAsync();
      await Assert.That(startRes.Failed).IsFalse();

      var port = ((IPEndPoint)listener.LocalAddress).Port;
      var uri = new Uri(string.Create(CultureInfo.InvariantCulture, $"ws://localhost:{port}/resilient-ws"));

      await using var client = ResilientClientFactory.CreateWs<BeskarPacket>(new WsTransportOptions { Path = "/" });
      var connectRes = await client.ConnectAsync(uri);

      await Assert.That(connectRes.Failed).IsFalse();
      await Assert.That(client.IsConnected).IsTrue();

      await client.DisconnectAsync();
      await Assert.That(client.IsConnected).IsFalse();

      var reconnectRes = await client.ConnectAsync();
      await Assert.That(reconnectRes.Failed).IsFalse();
      await Assert.That(client.IsConnected).IsTrue();
   }
}
