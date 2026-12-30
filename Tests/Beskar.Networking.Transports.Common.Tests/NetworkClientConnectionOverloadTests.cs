using System.Net;
using Beskar.Memory.Results;
using Beskar.Networking.Abstractions.Backoffs;
using Beskar.Networking.Abstractions.Enums;
using Beskar.Networking.Abstractions.Errors;
using Beskar.Networking.Abstractions.Extensions;
using Beskar.Networking.Abstractions.Interfaces;
using Beskar.Networking.Abstractions.Managed;
using Beskar.Networking.Abstractions.Models;
using Beskar.Networking.Abstractions.Options;
using Beskar.Networking.Abstractions.Utilities;

namespace Beskar.Networking.Transports.Common.Tests;

public sealed class NetworkClientConnectionOverloadTests
{
   [Test]
   public async Task CreateEndPointWithIpv4LiteralReturnsIpEndPoint()
   {
      var endPoint = NetworkEndPointParser.Create("127.0.0.1", 9000);

      await Assert.That(endPoint).IsTypeOf<IPEndPoint>();
      var ipEndPoint = (IPEndPoint)endPoint;
      await Assert.That(ipEndPoint.Address).IsEqualTo(IPAddress.Loopback);
      await Assert.That(ipEndPoint.Port).IsEqualTo(9000);
   }

   [Test]
   public async Task CreateEndPointWithBracketedIpv6LiteralReturnsIpEndPoint()
   {
      var endPoint = NetworkEndPointParser.Create("[::1]", 8443);

      await Assert.That(endPoint).IsTypeOf<IPEndPoint>();
      var ipEndPoint = (IPEndPoint)endPoint;
      await Assert.That(ipEndPoint.Address).IsEqualTo(IPAddress.IPv6Loopback);
      await Assert.That(ipEndPoint.Port).IsEqualTo(8443);
   }

   [Test]
   public async Task CreateEndPointWithHostnameReturnsDnsEndPoint()
   {
      var endPoint = NetworkEndPointParser.Create("broker.example.com", 1883);

      await Assert.That(endPoint).IsTypeOf<DnsEndPoint>();
      var dnsEndPoint = (DnsEndPoint)endPoint;
      await Assert.That(dnsEndPoint.Host).IsEqualTo("broker.example.com");
      await Assert.That(dnsEndPoint.Port).IsEqualTo(1883);
   }

   [Test]
   public async Task CreateEndPointWithIdnHostnameReturnsAsciiPunycodeDnsEndPoint()
   {
      var endPoint = NetworkEndPointParser.Create("bücher.example.com", 8883);

      await Assert.That(endPoint).IsTypeOf<DnsEndPoint>();
      var dnsEndPoint = (DnsEndPoint)endPoint;
      await Assert.That(dnsEndPoint.Host).IsEqualTo("xn--bcher-kva.example.com");
      await Assert.That(dnsEndPoint.Port).IsEqualTo(8883);
   }

   [Test]
   [Arguments(0)]
   [Arguments(-1)]
   [Arguments(65536)]
   public async Task CreateEndPointWithOutOfRangePortThrows(int port)
   {
      await Assert.That(() => NetworkEndPointParser.Create("localhost", port))
         .Throws<ArgumentOutOfRangeException>();
   }

   [Test]
   [Arguments("")]
   [Arguments("   ")]
   [Arguments("host\r\nInjected: 1")]
   [Arguments("host with space")]
   [Arguments("example.com/path")]
   [Arguments("[127.0.0.1]")]
   public async Task CreateEndPointWithInvalidHostThrows(string host)
   {
      await Assert.That(() => NetworkEndPointParser.Create(host, 8080))
         .Throws<ArgumentException>();
   }

   [Test]
   [Arguments("ws://example.com/chat", 80, false, "/chat")]
   [Arguments("wss://example.com/mqtt?v=5", 443, true, "/mqtt?v=5")]
   [Arguments("mqtt://broker.local", 1883, false, "/")]
   [Arguments("mqtts://broker.local", 8883, true, "/")]
   [Arguments("tcp://127.0.0.1:9001", 9001, false, "/")]
   [Arguments("tls://example.com:9443", 9443, true, "/")]
   [Arguments("quic://example.com:12000", 12000, true, "/")]
   [Arguments("udp://127.0.0.1:5000", 5000, false, "/")]
   public async Task ParseUriResolvesDefaultPortsTlsAndPath(
      string rawUri,
      int expectedPort,
      bool expectedTls,
      string expectedPath)
   {
      var parsed = NetworkEndPointParser.ParseUri(new Uri(rawUri));

      await Assert.That(parsed.Port).IsEqualTo(expectedPort);
      await Assert.That(parsed.UseTls).IsEqualTo(expectedTls);
      await Assert.That(parsed.PathAndQuery).IsEqualTo(expectedPath);
   }

   [Test]
   [Arguments("tcp://example.com")]
   [Arguments("tls://example.com")]
   [Arguments("quic://example.com")]
   [Arguments("udp://example.com")]
   public async Task ParseUriWithoutExplicitPortForNonDefaultSchemeThrows(string rawUri)
   {
      await Assert.That(() => NetworkEndPointParser.ParseUri(new Uri(rawUri)))
         .Throws<ArgumentException>();
   }

   [Test]
   public async Task ParseUriWithUnsupportedSchemeThrows()
   {
      await Assert.That(() => NetworkEndPointParser.ParseUri(new Uri("ftp://example.com/file")))
         .Throws<ArgumentException>();
   }

   [Test]
   public async Task ParseUriWithMismatchedTransportThrows()
   {
      await Assert.That(() => NetworkEndPointParser.ParseUri(new Uri("wss://example.com/ws"), TransportKind.Tcp))
         .Throws<ArgumentException>();

      await Assert.That(() => NetworkEndPointParser.ParseUri(new Uri("tcp://example.com:9000"), TransportKind.WebSocket))
         .Throws<ArgumentException>();
   }

   [Test]
   public async Task ParseUriWithRelativeUriThrows()
   {
      await Assert.That(() => NetworkEndPointParser.ParseUri(new Uri("/relative", UriKind.Relative)))
         .Throws<ArgumentException>();
   }

   [Test]
   public async Task FormatHostHeaderHandlesDnsAndIpEndPointsProperly()
   {
      var dnsWithCustomPort = NetworkEndPointParser.FormatHostHeader(new DnsEndPoint("example.com", 8080), 80);
      var dnsWithDefaultPort = NetworkEndPointParser.FormatHostHeader(new DnsEndPoint("example.com", 443), 443);
      var ipv4 = NetworkEndPointParser.FormatHostHeader(new IPEndPoint(IPAddress.Loopback, 9000), 80);
      var ipv6 = NetworkEndPointParser.FormatHostHeader(new IPEndPoint(IPAddress.IPv6Loopback, 8443), 443);

      await Assert.That(dnsWithCustomPort).IsEqualTo("example.com:8080");
      await Assert.That(dnsWithDefaultPort).IsEqualTo("example.com");
      await Assert.That(ipv4).IsEqualTo("127.0.0.1:9000");
      await Assert.That(ipv6).IsEqualTo("[::1]:8443");
   }

   [Test]
   public async Task NetworkClientExtensionsConnectAsyncHostPortDelegatesToEndPoint()
   {
      var mock = new PlainMockClient(TransportKind.Tcp);

      var result = await mock.ConnectAsync("broker.example.com", 1883);

      await Assert.That(result.Failed).IsTrue();
      await Assert.That(mock.LastEndPoint).IsTypeOf<DnsEndPoint>();
      if (mock.LastEndPoint is not DnsEndPoint dns)
      {
         throw new InvalidOperationException("Expected DnsEndPoint.");
      }

      await Assert.That(dns.Host).IsEqualTo("broker.example.com");
      await Assert.That(dns.Port).IsEqualTo(1883);
   }

   [Test]
   public async Task NetworkClientExtensionsConnectAsyncUriDelegatesToUriAwareClient()
   {
      var mock = new UriAwareMockClient(TransportKind.WebSocket);
      INetworkClient client = mock;

      var uri = new Uri("wss://chat.example.com:8443/room?id=7");
      await client.ConnectAsync(uri);

      await Assert.That(mock.LastUri).IsEqualTo(uri);
      await Assert.That(mock.LastEndPoint).IsNull();
   }

   [Test]
   public async Task NetworkClientExtensionsConnectAsyncStringUriDelegatesToUriAwareClient()
   {
      var mock = new UriAwareMockClient(TransportKind.WebSocket);
      INetworkClient client = mock;

      await client.ConnectAsync("ws://localhost:8080/ws");

      await Assert.That(mock.LastUri).IsEqualTo(new Uri("ws://localhost:8080/ws"));
   }

   [Test]
   public async Task ManagedNetworkClientPreservesUriAcrossReconnectAttempts()
   {
      var inner = new UriAwareMockClient(TransportKind.WebSocket);
      var reconnectOptions = new AutoReconnectOptions
      {
         IsEnabled = true,
         MaxRetryAttempts = 2,
         BackoffPolicy = new ConstantBackoffPolicy(TimeSpan.FromMilliseconds(5))
      };

      await using var managed = new NetworkClient(inner, reconnectOptions);
      var failedTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
      managed.ConnectionFailed.Add(_ =>
      {
         failedTcs.TrySetResult();
      });

      var uri = new Uri("wss://example.com:8443/events");
      await managed.ConnectAsync(uri);

      await failedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

      await Assert.That(inner.UriConnectCount).IsEqualTo(3);
      await Assert.That(inner.LastUri).IsEqualTo(uri);
      await Assert.That(inner.LastEndPoint).IsNull();
   }

   private sealed class PlainMockClient(TransportKind transport) : INetworkClient
   {
      public TransportKind Transport { get; } = transport;
      public bool IsConnected => false;
      public NetworkClientStats Stats => new();
      public INetworkSession? Session => null;
      public EndPoint? LocalAddress => null;
      public EndPoint? RemoteAddress => null;
      public EndPoint? LastEndPoint { get; private set; }

      public ValueTask<Result<INetworkSession, NetworkCodeError>> ConnectAsync(
         EndPoint endPoint, CancellationToken ct = default)
      {
         LastEndPoint = endPoint;
         return ValueTask.FromResult<Result<INetworkSession, NetworkCodeError>>(new NetworkCodeError(-1, "Mock"));
      }

      public ValueTask DisconnectAsync(CancellationToken ct = default) => ValueTask.CompletedTask;

      public ValueTask DisposeAsync() => ValueTask.CompletedTask;
   }

   private sealed class UriAwareMockClient(TransportKind transport) : IUriNetworkClient
   {
      private int _uriConnectCount;

      public TransportKind Transport { get; } = transport;
      public bool IsConnected => false;
      public NetworkClientStats Stats => new();
      public INetworkSession? Session => null;
      public EndPoint? LocalAddress => null;
      public EndPoint? RemoteAddress => null;
      public EndPoint? LastEndPoint { get; private set; }
      public Uri? LastUri { get; private set; }
      public int UriConnectCount => Volatile.Read(ref _uriConnectCount);

      public ValueTask<Result<INetworkSession, NetworkCodeError>> ConnectAsync(
         EndPoint endPoint, CancellationToken ct = default)
      {
         LastEndPoint = endPoint;
         return ValueTask.FromResult<Result<INetworkSession, NetworkCodeError>>(new NetworkCodeError(-1, "Mock"));
      }

      public ValueTask<Result<INetworkSession, NetworkCodeError>> ConnectAsync(
         Uri uri, CancellationToken ct = default)
      {
         LastUri = uri;
         Interlocked.Increment(ref _uriConnectCount);
         return ValueTask.FromResult<Result<INetworkSession, NetworkCodeError>>(new NetworkCodeError(-1, "Mock"));
      }

      public ValueTask DisconnectAsync(CancellationToken ct = default) => ValueTask.CompletedTask;

      public ValueTask DisposeAsync() => ValueTask.CompletedTask;
   }
}
