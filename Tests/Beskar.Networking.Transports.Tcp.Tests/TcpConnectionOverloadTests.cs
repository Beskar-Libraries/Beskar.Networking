using System.Buffers;
using System.Globalization;
using System.Net;
using System.Net.Security;
using Beskar.Networking.Abstractions.Extensions;
using Beskar.Networking.Transports.Quic;

namespace Beskar.Networking.Transports.Tcp.Tests;

[NotInParallel]
public sealed class TcpConnectionOverloadTests
{
   [Test]
   public async Task TcpClientConnectAsyncHostAndPortExchangesData()
   {
      await using var listener = new TcpNetworkListener(new IPEndPoint(IPAddress.Loopback, 0), new TcpTransportOptions());
      var bindResult = await listener.BindAsync();
      await Assert.That(bindResult.HasValue).IsTrue();

      var port = ((IPEndPoint)listener.LocalAddress).Port;

      await using var client = new TcpNetworkClient(new TcpTransportOptions());
      var connectResult = await client.ConnectAsync("127.0.0.1", port);
      if (!connectResult.HasValue)
      {
         throw new InvalidOperationException(connectResult.Error.Message);
      }

      var acceptResult = await listener.AcceptSessionAsync();
      if (!acceptResult.HasValue)
      {
         throw new InvalidOperationException(acceptResult.Error.Message);
      }

      await using var clientSession = connectResult.Success;
      await using var serverSession = acceptResult.Success;

      var clientStreamRes = await clientSession.AcceptStreamAsync();
      var serverStreamRes = await serverSession.AcceptStreamAsync();
      if (!clientStreamRes.HasValue)
      {
         throw new InvalidOperationException(clientStreamRes.Error.Message);
      }

      if (!serverStreamRes.HasValue)
      {
         throw new InvalidOperationException(serverStreamRes.Error.Message);
      }

      var payload = "Hello Tcp Host Port"u8.ToArray();
      await clientStreamRes.Success.Transport.Output.WriteAsync(payload);
      await clientStreamRes.Success.Transport.Output.FlushAsync();

      var read = await serverStreamRes.Success.Transport.Input.ReadAsync();
      var received = read.Buffer.ToArray();
      serverStreamRes.Success.Transport.Input.AdvanceTo(read.Buffer.End);

      await Assert.That(received).IsEquivalentTo(payload);
   }

   [Test]
   public async Task TcpClientConnectAsyncHostnameDnsEndPointSucceeds()
   {
      await using var listener = new TcpNetworkListener(new IPEndPoint(IPAddress.Loopback, 0), new TcpTransportOptions());
      var bindResult = await listener.BindAsync();
      await Assert.That(bindResult.HasValue).IsTrue();

      var port = ((IPEndPoint)listener.LocalAddress).Port;

      await using var client = new TcpNetworkClient(new TcpTransportOptions());
      var connectResult = await client.ConnectAsync("localhost", port);
      if (!connectResult.HasValue)
      {
         throw new InvalidOperationException(connectResult.Error.Message);
      }

      var acceptResult = await listener.AcceptSessionAsync();
      if (!acceptResult.HasValue)
      {
         throw new InvalidOperationException(acceptResult.Error.Message);
      }

      await acceptResult.Success.DisposeAsync();
      await connectResult.Success.DisposeAsync();
   }

   [Test]
   public async Task TcpClientConnectAsyncTcpUriSucceeds()
   {
      await using var listener = new TcpNetworkListener(new IPEndPoint(IPAddress.Loopback, 0), new TcpTransportOptions());
      var bindResult = await listener.BindAsync();
      await Assert.That(bindResult.HasValue).IsTrue();

      var port = ((IPEndPoint)listener.LocalAddress).Port;
      var uri = new Uri(string.Create(CultureInfo.InvariantCulture, $"tcp://127.0.0.1:{port}"));

      await using var client = new TcpNetworkClient(new TcpTransportOptions());
      var connectResult = await client.ConnectAsync(uri);
      if (!connectResult.HasValue)
      {
         throw new InvalidOperationException(connectResult.Error.Message);
      }

      var acceptResult = await listener.AcceptSessionAsync();
      if (!acceptResult.HasValue)
      {
         throw new InvalidOperationException(acceptResult.Error.Message);
      }

      await acceptResult.Success.DisposeAsync();
      await connectResult.Success.DisposeAsync();
   }

   [Test]
   public async Task TcpClientConnectAsyncTlsUriUpgradesToTlsWithoutMutatingOptions()
   {
      using var certificate = CertificateUtility.GenerateSelfSignedCertificate();

      var serverOptions = new TcpTransportOptions
      {
         UseSsl = true,
         SslServerOptions = new SslServerAuthenticationOptions
         {
            ServerCertificate = certificate,
            ClientCertificateRequired = false
         }
      };

      var clientSslOptions = new SslClientAuthenticationOptions
      {
         RemoteCertificateValidationCallback = (_, _, _, _) => true
      };

      var clientOptions = new TcpTransportOptions
      {
         UseSsl = false,
         SslClientOptions = clientSslOptions
      };

      await using var listener = new TcpNetworkListener(new IPEndPoint(IPAddress.Loopback, 0), serverOptions);
      var bindResult = await listener.BindAsync();
      await Assert.That(bindResult.HasValue).IsTrue();

      var port = ((IPEndPoint)listener.LocalAddress).Port;
      var uri = new Uri(string.Create(CultureInfo.InvariantCulture, $"tls://localhost:{port}"));

      await using var client = new TcpNetworkClient(clientOptions);
      var connectResult = await client.ConnectAsync(uri);
      if (!connectResult.HasValue)
      {
         throw new InvalidOperationException(connectResult.Error.Message);
      }

      var acceptResult = await listener.AcceptSessionAsync();
      if (!acceptResult.HasValue)
      {
         throw new InvalidOperationException(acceptResult.Error.Message);
      }

      await using var clientSession = connectResult.Success;
      await using var serverSession = acceptResult.Success;

      await Assert.That(clientSession.SecurityInfo.IsEncrypted).IsTrue();
      await Assert.That(serverSession.SecurityInfo.IsEncrypted).IsTrue();
      await Assert.That(clientOptions.UseSsl).IsFalse();
      await Assert.That(clientSslOptions.TargetHost).IsNull();

      var clientStreamRes = await clientSession.AcceptStreamAsync();
      var serverStreamRes = await serverSession.AcceptStreamAsync();
      if (!clientStreamRes.HasValue)
      {
         throw new InvalidOperationException(clientStreamRes.Error.Message);
      }

      if (!serverStreamRes.HasValue)
      {
         throw new InvalidOperationException(serverStreamRes.Error.Message);
      }

      var payload = "Encrypted Via Tls Uri"u8.ToArray();
      await clientStreamRes.Success.Transport.Output.WriteAsync(payload);
      await clientStreamRes.Success.Transport.Output.FlushAsync();

      var read = await serverStreamRes.Success.Transport.Input.ReadAsync();
      var received = read.Buffer.ToArray();
      serverStreamRes.Success.Transport.Input.AdvanceTo(read.Buffer.End);

      await Assert.That(received).IsEquivalentTo(payload);
   }

   [Test]
   public async Task TcpClientConnectAsyncPlainUriWhenUseSslEnabledThrows()
   {
      var clientOptions = new TcpTransportOptions
      {
         UseSsl = true
      };

      await using var client = new TcpNetworkClient(clientOptions);

      await Assert.That(async () => await client.ConnectAsync(new Uri("tcp://127.0.0.1:9000")))
         .Throws<ArgumentException>();
   }

   [Test]
   public async Task TcpClientConnectAsyncWebSocketUriThrows()
   {
      await using var client = new TcpNetworkClient(new TcpTransportOptions());

      await Assert.That(async () => await client.ConnectAsync(new Uri("ws://127.0.0.1:8080/chat")))
         .Throws<ArgumentException>();
   }
}
