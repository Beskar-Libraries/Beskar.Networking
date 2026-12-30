using System.Net.Security;
using Beskar.Mqtt.Common.Interfaces;
using Beskar.Networking.Abstractions.Interfaces;
using Beskar.Networking.Abstractions.Utilities;
using Beskar.Networking.Transports.Common.Options;
using Beskar.Networking.Transports.Quic;
using Beskar.Networking.Transports.Tcp;
using Beskar.Networking.Transports.Ws;
using Beskar.Utilities.Tracing;

namespace Beskar.Mqtt.Client;

/// <summary>
/// A factory for creating instances of <see cref="IMqttClient"/> configured with various transport types.
/// </summary>
public abstract class MqttClientFactory : IClientFactory<IMqttClient>
{
   protected MqttClientFactory()
   {
   }

   /// <summary>
   /// Creates a MQTT client instance given a network client.
   /// If you don't know what a network client is, you can use one of the factory methods to create one or
   /// use CreateTcp, CreateWs, or CreateQuic to create a mqtt client.
   /// </summary>
   /// <param name="networkClient"></param>
   /// <returns></returns>
   public static IMqttClient Create(INetworkClient networkClient)
   {
      TraceLogger.LogClientInfo("MqttClientFactory: Creating Custom MQTT client.");
      return new MqttClient(networkClient);
   }

   /// <summary>
   /// Creates an MQTT client instance configured with the transport matching the specified absolute URI scheme
   /// (<c>mqtt</c>, <c>mqtts</c>, <c>tcp</c>, <c>tls</c>, <c>ws</c>, <c>wss</c>, or <c>quic</c>).
   /// </summary>
   /// <param name="uri">The absolute broker URI used to select and configure the underlying transport.</param>
   /// <param name="sslClientOptions">Optional TLS client authentication options for encrypted schemes.</param>
   /// <returns>A new <see cref="IMqttClient"/> configured for the target URI scheme.</returns>
   public static IMqttClient Create(Uri uri, SslClientAuthenticationOptions? sslClientOptions = null)
   {
      var parsed = NetworkEndPointParser.ParseUri(uri);

      return parsed.Scheme switch
      {
         "mqtt" or "tcp" => CreateTcp(),
         "mqtts" or "tls" or "ssl" or "tcps" => CreateTcp(new TcpTransportOptions
         {
            UseSsl = true,
            SslClientOptions = SslClientOptionsHelper.WithTargetHostFallback(
               sslClientOptions,
               parsed.Host,
               createDefaultIfNull: true)
         }),
         "ws" => CreateWs(new WsTransportOptions
         {
            Path = parsed.PathAndQuery
         }),
         "wss" => CreateWs(new WsTransportOptions
         {
            Path = parsed.PathAndQuery,
            TcpOptions = new TcpTransportOptions
            {
               UseSsl = true,
               SslClientOptions = SslClientOptionsHelper.WithTargetHostFallback(
                  sslClientOptions,
                  parsed.Host,
                  createDefaultIfNull: true)
            }
         }),
         "quic" => CreateQuic(new QuicTransportOptions
         {
            SslClientOptions = SslClientOptionsHelper.WithTargetHostFallback(
               sslClientOptions,
               parsed.Host,
               createDefaultIfNull: true)
         }),
         _ => throw new ArgumentException($"URI scheme '{parsed.Scheme}' is not supported for MQTT clients.", nameof(uri))
      };
   }

   /// <summary>
   /// Creates an MQTT client instance configured with the transport matching the specified absolute URI string.
   /// </summary>
   /// <param name="uri">The absolute broker URI string used to select and configure the underlying transport.</param>
   /// <param name="sslClientOptions">Optional TLS client authentication options for encrypted schemes.</param>
   /// <returns>A new <see cref="IMqttClient"/> configured for the target URI scheme.</returns>
   public static IMqttClient Create(string uri, SslClientAuthenticationOptions? sslClientOptions = null)
   {
      return Create(NetworkEndPointParser.ParseAbsoluteUri(uri), sslClientOptions);
   }

   /// <summary>
   /// Creates an MQTT client instance that communicates over a standard TCP connection.
   /// </summary>
   /// <param name="options">Optional TCP transport options configuration.</param>
   /// <returns>A new <see cref="IMqttClient"/> instance configured with a TCP client transport.</returns>
   public static IMqttClient CreateTcp(TcpTransportOptions? options = null)
   {
      TraceLogger.LogClientInfo("MqttClientFactory: Creating TCP MQTT client.");

      options ??= new TcpTransportOptions();
      options.StreamOptions.IoQueueCount = 1;
      options.SocketOptions.IoQueueCount = 1;

      var underlying = new TcpNetworkClient(options);
      return new MqttClient(underlying);
   }

   /// <summary>
   /// Creates an MQTT client instance that communicates over a WebSocket connection.
   /// </summary>
   /// <param name="options">Optional WebSocket transport options configuration.</param>
   /// <returns>A new <see cref="IMqttClient"/> instance configured with a WebSocket client transport.</returns>
   public static IMqttClient CreateWs(WsTransportOptions? options = null)
   {
      TraceLogger.LogClientInfo("MqttClientFactory: Creating WebSocket MQTT client.");

      options ??= new WsTransportOptions();
      options.TcpOptions.StreamOptions.IoQueueCount = 1;
      options.TcpOptions.SocketOptions.IoQueueCount = 1;

      var underlying = new WsNetworkClient(options);
      return new MqttClient(underlying);
   }

   /// <summary>
   /// Creates an MQTT client instance that communicates over a multiplexed QUIC connection.
   /// </summary>
   /// <param name="options">Optional QUIC transport options configuration.</param>
   /// <returns>A new <see cref="IMqttClient"/> instance configured with a QUIC client transport.</returns>
   public static IMqttClient CreateQuic(QuicTransportOptions? options = null)
   {
      TraceLogger.LogClientInfo("MqttClientFactory: Creating QUIC MQTT client.");

      options ??= new QuicTransportOptions();
      options.StreamOptions.IoQueueCount = 1;

      var underlying = new QuicNetworkClient(options);
      return new MqttClient(underlying);
   }
}
