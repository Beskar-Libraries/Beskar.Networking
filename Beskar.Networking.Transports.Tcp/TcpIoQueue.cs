using System.Diagnostics.CodeAnalysis;
using System.IO.Pipelines;
using System.Net.Sockets;
using Beskar.Networking.Transports.Common.Settings;
using Beskar.Networking.Transports.Common.Sockets;
using Beskar.Networking.Transports.Common.Streams;
using Beskar.Utilities.Tracing;
using Beskar.Memory.Pools;

namespace Beskar.Networking.Transports.Tcp;

public sealed class TcpIoQueue : IDisposable
{
   private readonly TcpTransportOptions _options;
   private readonly Lock _lazyStreamSettingsLock = new();

   public SocketQueueSettings? SocketSettings { get; set; }
   public StreamQueueSettings? StreamSettings { get; set; }

   public AsyncDisposableObjectPool<SocketConnection>? SocketConnectionPool { get; init; }
   public AsyncDisposableObjectPool<StreamConnection>? StreamConnectionPool { get; init; }

   [MemberNotNullWhen(true, nameof(StreamSettings), nameof(StreamConnectionPool))]
   [MemberNotNullWhen(false, nameof(SocketSettings), nameof(SocketConnectionPool))]
   private bool UseStreamBased { get; init; }

   public TcpIoQueue(TcpTransportOptions options)
   {
      _options = options;

      if (options.IsStreamBased)
      {
         StreamSettings = options.StreamOptions.CreateQueueSettings();
         UseStreamBased = true;
         return;
      }

      SocketSettings = options.SocketOptions.CreateQueueSettings();
   }

   public IDuplexPipe Create(Socket socket, Stream? stream = null)
   {
      if (UseStreamBased)
      {
         ArgumentNullException.ThrowIfNull(stream);
         TraceLogger.LogNeutralInfo("Creating tcp stream connection of socket {0}", socket.RemoteEndPoint);

         var connection = StreamConnectionPool.Get(() => new StreamConnection(
            StreamSettings.ReceiveOptions, StreamSettings.SendOptions));

         connection.Initialize(stream);
         connection.Start();

         return connection;
      }

      if (stream is not null)
      {
         TraceLogger.LogNeutralInfo("Creating on-demand tcp stream connection of socket {0}", socket.RemoteEndPoint);
         var settings = GetOrCreateLazyStreamSettings();
         var connection = new StreamConnection(settings.ReceiveOptions, settings.SendOptions);

         connection.Initialize(stream);
         connection.Start();

         return connection;
      }

      TraceLogger.LogNeutralInfo("Creating tcp socket connection of socket {0}", socket.RemoteEndPoint);
      var socketConnection = SocketConnectionPool.Get(() => new SocketConnection(
         SocketSettings.ReceiveOptions, SocketSettings.SendOptions));

      socketConnection.Initialize(socket);
      socketConnection.Start();

      return socketConnection;
   }

   private StreamQueueSettings GetOrCreateLazyStreamSettings()
   {
      var existing = Volatile.Read(ref _lazyStreamSettings);
      if (existing is not null)
      {
         return existing;
      }

      lock (_lazyStreamSettingsLock)
      {
         existing = _lazyStreamSettings;
         if (existing is not null)
         {
            return existing;
         }

         existing = _options.StreamOptions.CreateQueueSettings();
         Volatile.Write(ref _lazyStreamSettings, existing);
         return existing;
      }
   }

   private StreamQueueSettings? _lazyStreamSettings;

   public void Dispose()
   {
      SocketSettings?.Dispose();
      StreamSettings?.Dispose();

      var lazy = Interlocked.Exchange(ref _lazyStreamSettings, null);
      lazy?.Dispose();
   }
}
