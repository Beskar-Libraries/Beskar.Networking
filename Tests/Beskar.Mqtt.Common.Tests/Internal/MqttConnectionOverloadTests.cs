using System.Globalization;
using System.Net;
using System.Net.Security;
using Beskar.Mqtt.Client;
using Beskar.Mqtt.Common.Builders.Connecting;
using Beskar.Mqtt.Common.Builders.Disconnecting;
using Beskar.Mqtt.Common.Extensions;
using Beskar.Mqtt.Server;
using Beskar.Networking.Transports.Quic;
using Beskar.Networking.Transports.Tcp;
using Beskar.Networking.Transports.Ws;

namespace Beskar.Mqtt.Common.Tests.Internal;

[NotInParallel]
public sealed class MqttConnectionOverloadTests
{
   [Test]
   public async Task ConnectOptionsCreateFromHostAndPortBuildsExpectedEndPoint()
   {
      var options = ConnectOptions.Create("broker.example.com", 1883)
         .WithClientId("sensor-01")
         .Build();

      await Assert.That(options.EndPoint).IsTypeOf<DnsEndPoint>();
      var dns = (DnsEndPoint)options.EndPoint;
      await Assert.That(dns.Host).IsEqualTo("broker.example.com");
      await Assert.That(dns.Port).IsEqualTo(1883);
      await Assert.That(options.Uri).IsNull();
   }

   [Test]
   public async Task ConnectOptionsCreateFromUriPreservesUriAndResolvesDefaultPorts()
   {
      var mqttsUri = new Uri("mqtts://broker.example.com");
      var options = ConnectOptions.Create(mqttsUri).Build();
      var clone = options.Clone();

      await Assert.That(options.EndPoint).IsTypeOf<DnsEndPoint>();
      await Assert.That(((DnsEndPoint)options.EndPoint).Port).IsEqualTo(8883);
      await Assert.That(options.Uri).IsEqualTo(mqttsUri);
      await Assert.That(clone.Uri).IsEqualTo(mqttsUri);

      var wssOptions = ConnectOptions.Create("wss://broker.example.com/mqtt").Build();
      await Assert.That(((DnsEndPoint)wssOptions.EndPoint).Port).IsEqualTo(443);
      await Assert.That(wssOptions.Uri).IsEqualTo(new Uri("wss://broker.example.com/mqtt"));
   }

   [Test]
   public async Task ConnectOptionsCreateFromUdpUriThrows()
   {
      await Assert.That(() => ConnectOptions.Create(new Uri("udp://127.0.0.1:1883")))
         .Throws<ArgumentException>();
   }

   [Test]
   public async Task MqttClientConnectAsyncHostPortAndMqttUriOverTcpSucceeds()
   {
      var listener = new TcpNetworkListener(new IPEndPoint(IPAddress.Loopback, 0), new TcpTransportOptions());
      var broker = MqttServerFactory.CreateBuilder()
         .WithDefaultClientIdGenerator()
         .Use(listener)
         .Build();

      var startRes = await broker.StartAsync();
      await Assert.That(startRes.Failed).IsFalse();

      try
      {
         var port = ((IPEndPoint)listener.LocalAddress).Port;

         await using var hostPortClient = MqttClientFactory.CreateTcp();
         var hostPortRes = await hostPortClient.ConnectAsync("127.0.0.1", port, b => b.WithClientId("host-port-client"));
         await Assert.That(hostPortRes.HasValue).IsTrue();
         await hostPortClient.DisconnectAsync(new DisconnectOptions());

         var mqttUri = new Uri(string.Create(CultureInfo.InvariantCulture, $"mqtt://127.0.0.1:{port}"));
         await using var uriClient = MqttClientFactory.Create(mqttUri);
         var uriRes = await uriClient.ConnectAsync(mqttUri, b => b.WithClientId("mqtt-uri-client"));
         await Assert.That(uriRes.HasValue).IsTrue();
         await uriClient.DisconnectAsync(new DisconnectOptions());
      }
      finally
      {
         await broker.StopAsync();
      }
   }

   [Test]
   public async Task MqttClientFactoryAndConnectAsyncOverWsAndWssUrisSucceed()
   {
      using var certificate = CertificateUtility.GenerateSelfSignedCertificate();

      var wsListener = new WsNetworkListener(
         new IPEndPoint(IPAddress.Loopback, 0),
         new WsTransportOptions { Path = "/mqtt" });

      var wssListener = new WsNetworkListener(
         new IPEndPoint(IPAddress.Loopback, 0),
         new WsTransportOptions
         {
            Path = "/mqtt-tls",
            TcpOptions = new TcpTransportOptions
            {
               UseSsl = true,
               SslServerOptions = new SslServerAuthenticationOptions
               {
                  ServerCertificate = certificate,
                  ClientCertificateRequired = false
               }
            }
         });

      var broker = MqttServerFactory.CreateBuilder()
         .WithDefaultClientIdGenerator()
         .Use(wsListener)
         .Use(wssListener)
         .Build();

      var startRes = await broker.StartAsync();
      await Assert.That(startRes.Failed).IsFalse();

      try
      {
         var wsPort = ((IPEndPoint)wsListener.LocalAddress).Port;
         var wsUri = new Uri(string.Create(CultureInfo.InvariantCulture, $"ws://localhost:{wsPort}/mqtt"));

         await using var wsClient = MqttClientFactory.Create(wsUri);
         var wsRes = await wsClient.ConnectAsync(wsUri, b => b.WithClientId("ws-uri-client"));
         await Assert.That(wsRes.HasValue).IsTrue();
         await wsClient.DisconnectAsync(new DisconnectOptions());

         var wssPort = ((IPEndPoint)wssListener.LocalAddress).Port;
         var wssUri = new Uri(string.Create(CultureInfo.InvariantCulture, $"wss://localhost:{wssPort}/mqtt-tls"));
         var sslOptions = new SslClientAuthenticationOptions
         {
            RemoteCertificateValidationCallback = (_, _, _, _) => true
         };

         await using var wssClient = MqttClientFactory.Create(wssUri, sslOptions);
         var wssRes = await wssClient.ConnectAsync(wssUri, b => b.WithClientId("wss-uri-client"));
         await Assert.That(wssRes.HasValue).IsTrue();
         await wssClient.DisconnectAsync(new DisconnectOptions());
      }
      finally
      {
         await broker.StopAsync();
      }
   }
}
