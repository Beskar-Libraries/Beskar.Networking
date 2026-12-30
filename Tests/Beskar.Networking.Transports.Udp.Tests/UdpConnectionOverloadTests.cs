using System.Buffers;
using System.Globalization;
using System.Net;
using Beskar.Networking.Abstractions.Extensions;

namespace Beskar.Networking.Transports.Udp.Tests;

[NotInParallel]
public sealed class UdpConnectionOverloadTests
{
   [Test]
   public async Task UdpClientConnectAsyncHostAndPortExchangesData()
   {
      await using var listener = new UdpNetworkListener(new IPEndPoint(IPAddress.Loopback, 0), new UdpTransportOptions());
      var bindResult = await listener.BindAsync();
      await Assert.That(bindResult.HasValue).IsTrue();

      var port = ((IPEndPoint)listener.LocalAddress).Port;

      await using var client = new UdpNetworkClient(new UdpTransportOptions());
      var connectResult = await client.ConnectAsync("127.0.0.1", port);
      if (!connectResult.HasValue)
      {
         throw new InvalidOperationException(connectResult.Error.Message);
      }

      await using var clientSession = connectResult.Success;
      var clientStreamRes = await clientSession.AcceptStreamAsync();
      if (!clientStreamRes.HasValue)
      {
         throw new InvalidOperationException(clientStreamRes.Error.Message);
      }

      var payload = "Hello Udp Host Port"u8.ToArray();
      await clientStreamRes.Success.Transport.Output.WriteAsync(payload);
      await clientStreamRes.Success.Transport.Output.FlushAsync();

      var acceptResult = await listener.AcceptSessionAsync();
      if (!acceptResult.HasValue)
      {
         throw new InvalidOperationException(acceptResult.Error.Message);
      }

      await using var serverSession = acceptResult.Success;

      var serverStreamRes = await serverSession.AcceptStreamAsync();
      if (!serverStreamRes.HasValue)
      {
         throw new InvalidOperationException(serverStreamRes.Error.Message);
      }

      var read = await serverStreamRes.Success.Transport.Input.ReadAsync();
      var received = read.Buffer.ToArray();
      serverStreamRes.Success.Transport.Input.AdvanceTo(read.Buffer.End);

      await Assert.That(received).IsEquivalentTo(payload);
   }

   [Test]
   public async Task UdpClientConnectAsyncDnsEndPointDoesNotThrowOnUnspecifiedAddressFamily()
   {
      await using var client = new UdpNetworkClient(new UdpTransportOptions());
      var connectResult = await client.ConnectAsync(new DnsEndPoint("localhost", 59991));

      if (!connectResult.HasValue)
      {
         throw new InvalidOperationException(connectResult.Error.Message);
      }

      await connectResult.Success.DisposeAsync();
   }

   [Test]
   public async Task UdpClientConnectAsyncUdpUriSucceeds()
   {
      await using var listener = new UdpNetworkListener(new IPEndPoint(IPAddress.Loopback, 0), new UdpTransportOptions());
      var bindResult = await listener.BindAsync();
      await Assert.That(bindResult.HasValue).IsTrue();

      var port = ((IPEndPoint)listener.LocalAddress).Port;
      var uri = new Uri(string.Create(CultureInfo.InvariantCulture, $"udp://127.0.0.1:{port}"));

      await using var client = new UdpNetworkClient(new UdpTransportOptions());
      var connectResult = await client.ConnectAsync(uri);
      if (!connectResult.HasValue)
      {
         throw new InvalidOperationException(connectResult.Error.Message);
      }

      await connectResult.Success.DisposeAsync();
   }

   [Test]
   public async Task UdpClientConnectAsyncTcpUriThrows()
   {
      await using var client = new UdpNetworkClient(new UdpTransportOptions());

      await Assert.That(async () => await client.ConnectAsync(new Uri("tcp://127.0.0.1:9000")))
         .Throws<ArgumentException>();
   }
}
