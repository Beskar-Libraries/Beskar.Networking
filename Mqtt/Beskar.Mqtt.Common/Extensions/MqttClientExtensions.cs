using Beskar.Memory.Results;
using Beskar.Memory.Results.Errors;
using Beskar.Mqtt.Common.Builders.Connecting;
using Beskar.Mqtt.Common.Interfaces;
using Beskar.Mqtt.Protocol.Results;

namespace Beskar.Mqtt.Common.Extensions;

/// <summary>
/// Provides hostname/port and URI connection convenience overloads for <see cref="IMqttClient"/>.
/// </summary>
public static class MqttClientExtensions
{
   /// <param name="client">The MQTT client to connect.</param>
   extension(IMqttClient client)
   {
      /// <summary>Connects to an MQTT broker using a host name or IP literal and port.</summary>
      public Task<Result<ClientConnectResult, StringError>> ConnectAsync(
         string host,
         int port,
         CancellationToken ct = default)
      {
         ArgumentNullException.ThrowIfNull(client);

         var options = ConnectOptions.Create(host, port).Build();
         return client.ConnectAsync(options, ct);
      }

      /// <summary>Connects to an MQTT broker using a host name or IP literal, port, and options configuration callback.</summary>
      public Task<Result<ClientConnectResult, StringError>> ConnectAsync(
         string host,
         int port,
         Action<ConnectOptionsBuilder> configure,
         CancellationToken ct = default)
      {
         ArgumentNullException.ThrowIfNull(client);
         ArgumentNullException.ThrowIfNull(configure);

         var builder = ConnectOptions.Create(host, port);
         configure(builder);

         return client.ConnectAsync(builder.Build(), ct);
      }

      /// <summary>Connects to an MQTT broker described by an absolute <see cref="Uri"/>.</summary>
      public Task<Result<ClientConnectResult, StringError>> ConnectAsync(
         Uri uri,
         CancellationToken ct = default)
      {
         ArgumentNullException.ThrowIfNull(client);

         var options = ConnectOptions.Create(uri).Build();
         return client.ConnectAsync(options, ct);
      }

      /// <summary>Connects to an MQTT broker described by an absolute <see cref="Uri"/> and options configuration callback.</summary>
      public Task<Result<ClientConnectResult, StringError>> ConnectAsync(
         Uri uri,
         Action<ConnectOptionsBuilder> configure,
         CancellationToken ct = default)
      {
         ArgumentNullException.ThrowIfNull(client);
         ArgumentNullException.ThrowIfNull(configure);

         var builder = ConnectOptions.Create(uri);
         configure(builder);

         return client.ConnectAsync(builder.Build(), ct);
      }

      /// <summary>Connects to an MQTT broker described by an absolute URI string.</summary>
      public Task<Result<ClientConnectResult, StringError>> ConnectAsync(
         string uri,
         CancellationToken ct = default)
      {
         ArgumentNullException.ThrowIfNull(client);

         var options = ConnectOptions.Create(uri).Build();
         return client.ConnectAsync(options, ct);
      }

      /// <summary>Connects to an MQTT broker described by an absolute URI string and options configuration callback.</summary>
      public Task<Result<ClientConnectResult, StringError>> ConnectAsync(
         string uri,
         Action<ConnectOptionsBuilder> configure,
         CancellationToken ct = default)
      {
         ArgumentNullException.ThrowIfNull(client);
         ArgumentNullException.ThrowIfNull(configure);

         var builder = ConnectOptions.Create(uri);
         configure(builder);

         return client.ConnectAsync(builder.Build(), ct);
      }
   }
}
