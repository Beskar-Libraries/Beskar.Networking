using System.Buffers;
using System.Globalization;
using System.Net;
using System.Net.Security;
using Beskar.Networking.Abstractions.Extensions;
using Beskar.Networking.Transports.Quic;
using Beskar.Networking.Transports.Tcp;

namespace Beskar.Networking.Transports.Ws.Tests;

[NotInParallel]
public sealed class WsConnectionOverloadTests
{
   [Test]
   public async Task WsClientConnectAsyncWsUriUsesUriPathAndCapturesCleanHostHeader()
   {
      var serverOptions = new WsTransportOptions
      {
         Path = "/custom-room",
         GatherHeaders = true
      };

      await using var listener = new WsNetworkListener(new IPEndPoint(IPAddress.Loopback, 0), serverOptions);
      var bindResult = await listener.BindAsync();
      await Assert.That(bindResult.HasValue).IsTrue();

      var port = ((IPEndPoint)listener.LocalAddress).Port;
      var uri = new Uri(string.Create(CultureInfo.InvariantCulture, $"ws://localhost:{port}/custom-room"));

      var clientOptions = new WsTransportOptions
      {
         Path = "/"
      };

      await using var client = new WsNetworkClient(clientOptions);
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

      await Assert.That(clientOptions.Path).IsEqualTo("/");

      var hasHeaders = serverSession.Properties.TryGet<Dictionary<string, string>>("HttpRequestHeaders", out var requestHeaders);
      await Assert.That(hasHeaders).IsTrue();
      await Assert.That(requestHeaders).IsNotNull();
      await Assert.That(requestHeaders?["Host"]).IsEqualTo(
         string.Create(CultureInfo.InvariantCulture, $"localhost:{port}"));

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

      var payload = "Hello Ws Uri"u8.ToArray();
      await clientStreamRes.Success.Transport.Output.WriteAsync(payload);
      await clientStreamRes.Success.Transport.Output.FlushAsync();

      var read = await serverStreamRes.Success.Transport.Input.ReadAsync();
      var received = read.Buffer.ToArray();
      serverStreamRes.Success.Transport.Input.AdvanceTo(read.Buffer.End);

      await Assert.That(received).IsEquivalentTo(payload);
   }

   [Test]
   public async Task WsClientConnectAsyncWssUriNegotiatesTlsAndPathWithoutMutatingOptions()
   {
      using var certificate = CertificateUtility.GenerateSelfSignedCertificate();

      var serverOptions = new WsTransportOptions
      {
         Path = "/secure-ws",
         TcpOptions = new TcpTransportOptions
         {
            UseSsl = true,
            SslServerOptions = new SslServerAuthenticationOptions
            {
               ServerCertificate = certificate,
               ClientCertificateRequired = false
            }
         }
      };

      var clientSslOptions = new SslClientAuthenticationOptions
      {
         RemoteCertificateValidationCallback = (_, _, _, _) => true
      };

      var clientOptions = new WsTransportOptions
      {
         Path = "/",
         TcpOptions = new TcpTransportOptions
         {
            UseSsl = false,
            SslClientOptions = clientSslOptions
         }
      };

      await using var listener = new WsNetworkListener(new IPEndPoint(IPAddress.Loopback, 0), serverOptions);
      var bindResult = await listener.BindAsync();
      await Assert.That(bindResult.HasValue).IsTrue();

      var port = ((IPEndPoint)listener.LocalAddress).Port;
      var uri = new Uri(string.Create(CultureInfo.InvariantCulture, $"wss://localhost:{port}/secure-ws"));

      await using var client = new WsNetworkClient(clientOptions);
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
      await Assert.That(clientOptions.Path).IsEqualTo("/");
      await Assert.That(clientOptions.TcpOptions.UseSsl).IsFalse();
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

      var payload = "Encrypted Wss Uri Payload"u8.ToArray();
      await clientStreamRes.Success.Transport.Output.WriteAsync(payload);
      await clientStreamRes.Success.Transport.Output.FlushAsync();

      var read = await serverStreamRes.Success.Transport.Input.ReadAsync();
      var received = read.Buffer.ToArray();
      serverStreamRes.Success.Transport.Input.AdvanceTo(read.Buffer.End);

      await Assert.That(received).IsEquivalentTo(payload);
   }

   [Test]
   public async Task WsClientConnectAsyncHostAndPortWithDnsEndPointFormatsCleanHostHeader()
   {
      var serverOptions = new WsTransportOptions
      {
         Path = "/dns-check",
         GatherHeaders = true
      };

      await using var listener = new WsNetworkListener(new IPEndPoint(IPAddress.Loopback, 0), serverOptions);
      var bindResult = await listener.BindAsync();
      await Assert.That(bindResult.HasValue).IsTrue();

      var port = ((IPEndPoint)listener.LocalAddress).Port;

      await using var client = new WsNetworkClient(new WsTransportOptions { Path = "/dns-check" });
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

      await using var clientSession = connectResult.Success;
      await using var serverSession = acceptResult.Success;

      var hasHeaders = serverSession.Properties.TryGet<Dictionary<string, string>>("HttpRequestHeaders", out var requestHeaders);
      await Assert.That(hasHeaders).IsTrue();
      await Assert.That(requestHeaders).IsNotNull();
      await Assert.That(requestHeaders?["Host"]).IsEqualTo(
         string.Create(CultureInfo.InvariantCulture, $"localhost:{port}"));
   }

   [Test]
   public async Task WsClientConnectAsyncPlainWsUriWhenUseSslEnabledThrows()
   {
      var clientOptions = new WsTransportOptions
      {
         TcpOptions = new TcpTransportOptions
         {
            UseSsl = true
         }
      };

      await using var client = new WsNetworkClient(clientOptions);

      await Assert.That(async () => await client.ConnectAsync(new Uri("ws://localhost:8080/chat")))
         .Throws<ArgumentException>();
   }
}
