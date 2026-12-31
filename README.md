<p align="center">
   <img src="https://raw.githubusercontent.com/Beskar-Libraries/Beskar.Networking/master/Resources/banner.png" alt="Beskar.Networking" width="100%" />
</p>
<p align="center">
   Fast, <code>.NET 11</code> native, high-performance, low-allocation, NativeAOT-compatible networking library.<br/>
   Built for modern <code>C#</code> with TCP, WebSockets, QUIC, UDP, UDS, Named Pipes, Memory, MQTT, Resilient framing, Raft consensus, Reliable UDP Datagrams, and Distributed Jobs.<br/>
   No external runtime dependencies besides <b>Beskar</b>.<br/><br/>
   <a href="#about">About</a>
   ·
   <a href="#architecture">Architecture</a>
   ·
   <a href="#nuget-packages">Packages</a>
   ·
   <a href="#quick-start">Quick Start</a>
   ·
   <a href="#api-overview">API Overview</a>
   ·
   <a href="#roslyn-source-generators">Source Generators</a>
   ·
   <a href="#transport-comparison">Transports</a>
   ·
   <a href="#examples">Examples</a>
   ·
   <a href="#documentation">Documentation</a>
   ·
   <a href="#performance-benchmarks">Performance</a>
</p>
<br/>

---
<br/>

![.NET 11](https://img.shields.io/badge/.NET-11.0-blueviolet)
![Code Poetry](https://img.shields.io/badge/code-is_poetry-orange)
![Issues](https://img.shields.io/github/issues/Beskar-Libraries/Beskar.Networking)
![Repo Size](https://img.shields.io/github/repo-size/Beskar-Libraries/Beskar.Networking.svg)
[![License: MITNC-1.1](https://img.shields.io/badge/License-MITNC--1.1-red.svg)](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/LICENSE.md)

## About

`Beskar.Networking` is a high-performance, low-allocation networking ecosystem built for modern **`.NET 11`** and **`C#`**. It combines unified `System.IO.Pipelines` transport abstractions with turnkey protocols, distributed consensus, reliable real-time UDP, and distributed job orchestration:

- **Extreme Performance & Low Allocation**: From **100,000** up to **12,700,000+** messages/packets per second using `System.IO.Pipelines`, `Span<T>`, direct memory pooling, and non-blocking IO queues (`TcpIoQueueRegistry` / `TcpIoQueue`).
- **NativeAOT & Full-Trim Ready**: All 25 runtime packages target `.NET 11` with `<IsAotCompatible>true</IsAotCompatible>` and ship bundled XML IntelliSense documentation.
- **Unified Transport Abstractions**: Write your network layer once against `INetworkListener`, `INetworkClient`, `INetworkSession`, and `INetworkStream`, then swap between TCP (with TLS 1.2/1.3), WebSockets (WS/WSS), QUIC, UDP, Unix Domain Sockets (UDS), Named Pipes, or In-Memory dynamically, including hostname/port and URI connection overloads.
- **Full MQTT v3.1.1 & v5.0 Engine**: Broker and client over any transport with QoS 0/1/2, retained message persistence, offline crash-safe queuing, topic aliases, LWT, user properties, and `IAsyncEnumerable<T>` subscription streaming.
- **Resilient Engine, Raft Consensus, Datagram UDP & Distributed Jobs**: Connection-resilient framed servers/clients with auto-reconnect and HMAC auth, a full Raft consensus engine with crash-safe WAL persistence, a standalone multi-channel reliable UDP engine (`Beskar.Networking.Datagram`) with AEAD and NAT hole punching, and MQTT-backed distributed jobs (`Beskar.Jobs.*`) with Cron and DAG continuations.
- **Roslyn Incremental Source Generators**: Compile-time framing codecs (`[GenerateFramingProtocol]`), zero-allocation MQTT topics (`[GeneratedMqttTopic]`), and strongly-typed distributed job handlers (`[GeneratedJobHandler]`).
- **Built-in Chaos Engineering & Native Telemetry**: Fault injection (latency jitter, packet drops, reordering, bandwidth caps, abrupt teardowns) and built-in `System.Diagnostics.Metrics` / OpenTelemetry meters across transports, resilient, MQTT, Datagram, and Jobs.
- **Comprehensive Test Suite & Zero Third-Party Runtime Dependencies**: Covered by **1,260+ automated tests** across all **14 test projects** (MQTT broker & client, core protocol & framing, all transports, Datagram reliable UDP, Raft consensus, distributed jobs, and incremental generator cacheability), with no external runtime dependencies beyond .NET and Beskar.

---

## Architecture

Most packages build cleanly on `Beskar.Networking.Abstractions` and swap transports freely, while `Beskar.Networking.Datagram` operates directly over UDP sockets for zero-stream-overhead real-time datagrams:

```mermaid
flowchart TD
    abs["Beskar.Networking.Abstractions (INetworkListener, INetworkClient, Pipelines)"]
    transports["Transports (TCP, WS/WSS, QUIC, UDP, UDS, Named Pipes, Memory)"]
    resilient["Beskar.Networking.Resilient (Framing, Keep-Alive, Auto-Reconnect, Auth)"]
    mqtt["Beskar.Mqtt (v3.1.1 & v5.0 Broker / Client)"]
    raft["Beskar.Networking.Raft (Quorum Consensus & WAL)"]
    jobs["Beskar.Jobs (Scheduler, Workers, Cron & DAG Workflows)"]
    datagram["Beskar.Networking.Datagram (Standalone Reliable Multi-Channel UDP + AEAD + NAT)"]

    abs --> transports
    transports --> resilient
    transports --> mqtt
    transports --> raft
    mqtt --> jobs
```

---

## NuGet Packages

### Which package do I install?

| Goal / Workload | Recommended Package(s) | Install Command |
| :--- | :--- | :--- |
| **Raw byte pipelines / custom wire protocol** | `Beskar.Networking.Transports.Tcp` (or `Ws`, `Quic`, `Udp`, `Uds`, `NamedPipes`, `Memory`) | `dotnet add package Beskar.Networking.Transports.Tcp` |
| **MQTT v3.1.1 / v5.0 broker & clients** | `Beskar.Mqtt.Server`, `Beskar.Mqtt.Client` | `dotnet add package Beskar.Mqtt.Server` / `Beskar.Mqtt.Client` |
| **Auto-reconnecting framed real-time services** | `Beskar.Networking.Resilient.Server`, `Beskar.Networking.Resilient.Client` | `dotnet add package Beskar.Networking.Resilient.Server` / `Beskar.Networking.Resilient.Client` |
| **Replicated state machine / leader election** | `Beskar.Networking.Raft` + any transport (e.g. `Transports.Tcp`) | `dotnet add package Beskar.Networking.Raft` |
| **Multiplayer games / low-latency multi-channel UDP** | `Beskar.Networking.Datagram` | `dotnet add package Beskar.Networking.Datagram` |
| **Distributed background jobs, Cron & DAG workflows** | `Beskar.Jobs.Scheduler`, `Beskar.Jobs.Worker`, `Beskar.Jobs.Client` | `dotnet add package Beskar.Jobs.Scheduler` / `Worker` / `Client` |

### Core Transports

| Package | Description | NuGet |
| :--- | :--- | :--- |
| **Beskar.Networking.Transports.Tcp** | High-performance native TCP transport supporting TLS 1.2/1.3. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Networking.Transports.Tcp.svg)](https://www.nuget.org/packages/Beskar.Networking.Transports.Tcp/) |
| **Beskar.Networking.Transports.Ws** | WebSocket (`ws://` / `wss://`) transport adapter wrapping framed duplex pipelines. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Networking.Transports.Ws.svg)](https://www.nuget.org/packages/Beskar.Networking.Transports.Ws/) |
| **Beskar.Networking.Transports.Quic** | Multiplexed and encrypted QUIC transport built on native .NET libraries. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Networking.Transports.Quic.svg)](https://www.nuget.org/packages/Beskar.Networking.Transports.Quic/) |
| **Beskar.Networking.Transports.Udp** | High-performance virtualized session-multiplexed UDP transport. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Networking.Transports.Udp.svg)](https://www.nuget.org/packages/Beskar.Networking.Transports.Udp/) |
| **Beskar.Networking.Transports.Uds** | Native Unix Domain Sockets (UDS) local IPC transport. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Networking.Transports.Uds.svg)](https://www.nuget.org/packages/Beskar.Networking.Transports.Uds/) |
| **Beskar.Networking.Transports.NamedPipes** | Native local Inter-Process Communication (IPC) Named Pipes transport. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Networking.Transports.NamedPipes.svg)](https://www.nuget.org/packages/Beskar.Networking.Transports.NamedPipes/) |
| **Beskar.Networking.Transports.Memory** | Fast, zero-allocation in-memory transport for tests and local IPC. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Networking.Transports.Memory.svg)](https://www.nuget.org/packages/Beskar.Networking.Transports.Memory/) |

### Protocols & Messaging

| Package | Description | NuGet |
| :--- | :--- | :--- |
| **Beskar.Mqtt.Server** | High-performance, low-allocation MQTT broker/server for v3.1.1 and v5.0 over any transport. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Mqtt.Server.svg)](https://www.nuget.org/packages/Beskar.Mqtt.Server/) |
| **Beskar.Mqtt.Client** | Lightweight MQTT client for v3.1.1 and v5.0 with URI factory support and streaming subscriptions. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Mqtt.Client.svg)](https://www.nuget.org/packages/Beskar.Mqtt.Client/) |
| **Beskar.Networking.Resilient.Server** | Event-driven resilient server wrapper supporting keep-alives, challenge-response auth, and custom framing over any transport. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Networking.Resilient.Server.svg)](https://www.nuget.org/packages/Beskar.Networking.Resilient.Server/) |
| **Beskar.Networking.Resilient.Client** | Resilient client wrapper supporting automatic reconnection, keep-alives, handshakes, and custom framing. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Networking.Resilient.Client.svg)](https://www.nuget.org/packages/Beskar.Networking.Resilient.Client/) |

### Consensus, Real-Time UDP & Distributed Jobs

| Package | Description | NuGet |
| :--- | :--- | :--- |
| **Beskar.Networking.Raft** | Low-allocation Raft consensus engine with quorum replication, leader election, snapshotting, and WAL storage over any transport. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Networking.Raft.svg)](https://www.nuget.org/packages/Beskar.Networking.Raft/) |
| **Beskar.Networking.Datagram** | Standalone multi-channel reliable/unreliable UDP engine with AEAD protection, adaptive congestion control, multi-peer routing, and NAT hole punching. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Networking.Datagram.svg)](https://www.nuget.org/packages/Beskar.Networking.Datagram/) |
| **Beskar.Jobs.Scheduler** | Distributed job coordinator with zero-allocation Cron scheduling, DAG continuations, load-balanced worker routing, and LWT crash recovery over MQTT. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Jobs.Scheduler.svg)](https://www.nuget.org/packages/Beskar.Jobs.Scheduler/) |
| **Beskar.Jobs.Worker** | Distributed job execution node supporting source-generated `[GeneratedJobHandler]` handlers, bounded concurrency, and live progress reporting. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Jobs.Worker.svg)](https://www.nuget.org/packages/Beskar.Jobs.Worker/) |
| **Beskar.Jobs.Client** | High-level job producer client for enqueuing jobs, chaining continuations, registering Cron schedules, and streaming real-time progress over MQTT. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Jobs.Client.svg)](https://www.nuget.org/packages/Beskar.Jobs.Client/) |

---

## Quick Start

Pick the layer that matches your workload - every snippet below is self-contained for a blank `.NET 11` console application.

### 1. Bare-Metal Transport API (Low-Level)
> **Best for:** Maximum speed and direct byte control over `System.IO.Pipelines` with zero framework overhead (custom wire protocols, proxies, specialized microservices).

```bash
dotnet add package Beskar.Networking.Transports.Tcp
```

```csharp
using System.Net;
using System.Text;
using Beskar.Networking.Abstractions.Extensions;
using Beskar.Networking.Transports.Tcp;

var endPoint = new IPEndPoint(IPAddress.Loopback, 9000);

// 1. Server Listener
await using var listener = new TcpNetworkListener(endPoint, new TcpTransportOptions());
await listener.BindAsync();

var serverTask = Task.Run(async () =>
{
   var sessionResult = await listener.AcceptSessionAsync();
   if (!sessionResult.HasValue) return;

   await using var session = sessionResult.Success;
   var streamResult = await session.AcceptStreamAsync();
   if (!streamResult.HasValue) return;

   var readResult = await streamResult.Success.Transport.Input.ReadAsync();
   Console.WriteLine($"Received: {Encoding.UTF8.GetString(readResult.Buffer.FirstSpan)}");
});

// 2. Client Connection (use IoQueueCount = 1 for single-connection clients)
var clientOptions = new TcpTransportOptions();
clientOptions.SocketOptions.IoQueueCount = 1;
clientOptions.StreamOptions.IoQueueCount = 1;

await using var client = new TcpNetworkClient(clientOptions);
var connectResult = await client.ConnectAsync("127.0.0.1", 9000);
if (connectResult.HasValue)
{
   await using var session = connectResult.Success;
   var streamResult = await session.AcceptStreamAsync();
   if (streamResult.HasValue)
   {
      await streamResult.Success.Transport.Output.WriteAsync("Hello Bare Metal!"u8.ToArray());
   }
}

await serverTask;
```

### 2. Full MQTT Broker & Client (v3.1.1 & v5.0)
> **Best for:** IoT fleets, event-driven microservices, and telemetry pipelines over any transport (TCP, TLS, WebSockets, QUIC, UDS, Named Pipes, or Memory).

```bash
dotnet add package Beskar.Mqtt.Server
dotnet add package Beskar.Mqtt.Client
```

```csharp
using System.Text;
using Beskar.Mqtt.Client;
using Beskar.Mqtt.Common.Builders.Disconnecting;
using Beskar.Mqtt.Common.Builders.Publishing;
using Beskar.Mqtt.Common.Builders.Subscribing;
using Beskar.Mqtt.Common.Extensions;
using Beskar.Mqtt.Protocol.Enums;
using Beskar.Mqtt.Server;

const string brokerUri = "mqtt://127.0.0.1:1883";

// 1. Start the MQTT v5.0 Broker
var broker = MqttServerFactory.CreateBuilder()
   .WithDefaultClientIdGenerator()
   .UseTcp(1883)
   .Build();
await broker.StartAsync();

// 2. Subscriber Client (URI factory selects TCP / TLS / WS / WSS / QUIC automatically)
await using var subClient = MqttClientFactory.Create(brokerUri);
subClient.AddMessageReceiveHandler((ctx, ct) =>
{
   Console.WriteLine($"Received [{ctx.Message.Topic}]: {Encoding.UTF8.GetString(ctx.Message.Payload.Span)}");
   return ValueTask.CompletedTask;
});
await subClient.ConnectAsync(brokerUri);
await subClient.SubscribeAsync(SubscribeOptions.Create()
   .WithTopicFilter("sensors/temp", QualityOfServiceType.AtLeastOnce)
   .Build());

// 3. Publisher Client
await using var pubClient = MqttClientFactory.Create(brokerUri);
await pubClient.ConnectAsync(brokerUri);
await pubClient.PublishAsync(PublishOptions.Create()
   .WithTopic("sensors/temp")
   .WithPayload("{ \"celsius\": 22.5 }")
   .WithQualityOfService(QualityOfServiceType.AtLeastOnce)
   .Build());

await Task.Delay(500);

await subClient.DisconnectAsync(new DisconnectOptions());
await pubClient.DisconnectAsync(new DisconnectOptions());
await broker.StopAsync();
```

### 3. Resilient Managed Engine (Event-Driven)
> **Best for:** Real-time services, chat systems, and financial streaming needing automatic reconnection, keep-alive RTT heartbeats, HMAC auth, and custom framing without socket boilerplate.

```bash
dotnet add package Beskar.Networking.Resilient.Server
dotnet add package Beskar.Networking.Resilient.Client
```

```csharp
using System.Buffers;
using System.Net;
using System.Text;
using Beskar.Networking.Protocol.Frames;
using Beskar.Networking.Resilient.Client;
using Beskar.Networking.Resilient.Server;

var endPoint = new IPEndPoint(IPAddress.Loopback, 9005);

// 1. Resilient Server
await using var server = ResilientServerFactory.CreateBuilder()
   .UseTcp(endPoint)
   .Build();

server.Events.FrameReceived.Add((ctx, ct) =>
{
   var text = Encoding.UTF8.GetString(ctx.Frame.GetPayloadSequence().ToArray());
   Console.WriteLine($"Server received: {text}");

   return ctx.Client.SendAsync(BeskarPacket.CreateMessage("Pong!"u8.ToArray()), ct);
});
await server.StartAsync();

// 2. Resilient Client (with Auto-Reconnect enabled)
await using var client = ResilientClientFactory.CreateTcp<BeskarPacket>(clientOptions: new ResilientClientOptions
{
   Reconnecting = new ResilientClientReconnectionOptions { AutoReconnect = true }
});

client.Events.FrameReceived.Add((ctx, ct) =>
{
   Console.WriteLine($"Client received: {Encoding.UTF8.GetString(ctx.Frame.GetPayloadSequence().ToArray())}");
   return ValueTask.CompletedTask;
});

await client.ConnectAsync("127.0.0.1", 9005);
await client.SendAsync(BeskarPacket.CreateMessage("Ping!"u8.ToArray()));

await Task.Delay(500);
```

### 4. Distributed Raft Consensus (Leader Election & Log Replication)
> **Best for:** Distributed key-value stores, metadata coordination, and strongly consistent replicated state machines with crash-safe WAL persistence over any Beskar transport.

```bash
dotnet add package Beskar.Networking.Raft
dotnet add package Beskar.Networking.Transports.Tcp
```

```csharp
using System.Net;
using System.Text;
using Beskar.Networking.Raft;
using Beskar.Networking.Raft.Enums;
using Beskar.Networking.Raft.Options;
using Beskar.Networking.Raft.StateMachine;
using Beskar.Networking.Raft.Storage;
using Beskar.Networking.Raft.Transport;
using Beskar.Networking.Transports.Tcp;

var options = new RaftNodeOptions
{
   NodeId = "node-1",
   Peers = ["node-2", "node-3"],
   ElectionTimeoutMin = TimeSpan.FromMilliseconds(150),
   ElectionTimeoutMax = TimeSpan.FromMilliseconds(300),
   HeartbeatInterval = TimeSpan.FromMilliseconds(50)
};

var storage = new FileRaftLogStorage("./cluster-data/node-1");
var stateMachine = new ConsoleStateMachine();
var tcpOptions = new TcpTransportOptions();
var listener = new TcpNetworkListener(new IPEndPoint(IPAddress.Loopback, 11050), tcpOptions);
var transport = new RaftNetworkTransport(listener, [
   new RaftPeerEndpoint("node-2", new IPEndPoint(IPAddress.Loopback, 11051), () => new TcpNetworkClient(tcpOptions)),
   new RaftPeerEndpoint("node-3", new IPEndPoint(IPAddress.Loopback, 11052), () => new TcpNetworkClient(tcpOptions))
]);

await using var node = new RaftNode(options, storage, stateMachine, transport);
await node.StartAsync();

if (node.Role == RaftRole.Leader)
{
   var result = await node.ProposeAsync("SET cluster_state active"u8.ToArray());
   Console.WriteLine($"Quorum commit response: {Encoding.UTF8.GetString(result.Span)}");
}

sealed class ConsoleStateMachine : IRaftStateMachine
{
   public ValueTask<ReadOnlyMemory<byte>> ApplyAsync(ReadOnlyMemory<byte> command, ulong logIndex, CancellationToken ct = default)
   {
      Console.WriteLine($"Applied log #{logIndex}: {Encoding.UTF8.GetString(command.Span)}");
      return ValueTask.FromResult<ReadOnlyMemory<byte>>("OK"u8.ToArray());
   }
}
```

### 5. Datagram Reliable UDP (Multi-Channel Real-Time)
> **Best for:** Multiplayer games, simulations, and real-time control loops needing 5 mixed reliable/unreliable delivery modes, piggybacked ACKs, AEAD packet protection, and NAT hole punching directly over UDP.

```bash
dotnet add package Beskar.Networking.Datagram
```

```csharp
using System.Net;
using System.Text;
using Beskar.Networking.Datagram;
using Beskar.Networking.Datagram.Enums;
using Beskar.Networking.Datagram.Options;

var serverEndPoint = new IPEndPoint(IPAddress.Loopback, 9100);
var options = new DatagramOptions { DispatchMode = DatagramEventDispatchMode.Async }
   .AddChannel(0, DatagramDeliveryMode.ReliableOrdered, priority: 255)
   .AddChannel(1, DatagramDeliveryMode.UnreliableSequenced, priority: 150)
   .AddChannel(2, DatagramDeliveryMode.ReliableUnordered, priority: 200);

// 1. Multi-Peer Server (register event callbacks before calling Start)
await using var server = new DatagramHost(serverEndPoint, options);
server.Events.ValidateConnection = ctx =>
{
   ctx.PeerTag = Encoding.UTF8.GetString(ctx.ConnectMetadata.Span);
   return ValueTask.CompletedTask;
};
server.Events.MessageReceived = (peer, channelId, mode, payload, ct) =>
{
   Console.WriteLine($"[{peer.Tag}] ch={channelId} ({mode}): {Encoding.UTF8.GetString(payload.Span)}");
   return ValueTask.CompletedTask;
};
server.Start();

// 2. Client Peer connecting and sending across mixed reliable/unreliable channels
await using var client = new DatagramHost(options);
client.Start();
var serverPeer = await client.ConnectAsync(serverEndPoint, "player-1"u8.ToArray());
serverPeer.TrySend(0, "ready"u8);
serverPeer.TrySend(1, "pos:12,48"u8);

await Task.Delay(250);
```

### 6. Distributed Jobs over MQTT (Cron, DAGs & Live Progress)
> **Best for:** Distributed background work queues, recurring Cron jobs, DAG continuation workflows, automatic retries, LWT worker failover, and real-time progress streaming.

```bash
dotnet add package Beskar.Jobs.Scheduler
dotnet add package Beskar.Jobs.Worker
dotnet add package Beskar.Jobs.Client
```

```csharp
using System.Net;
using Beskar.Jobs.Client;
using Beskar.Jobs.Common.Attributes;
using Beskar.Jobs.Common.Enums;
using Beskar.Jobs.Common.Interfaces;
using Beskar.Jobs.Scheduler;
using Beskar.Jobs.Worker;
using Beskar.Mqtt.Server;

var endPoint = new IPEndPoint(IPAddress.Loopback, 18881);

// 1. MQTT v5.0 Broker + Job Scheduler
var broker = MqttServerFactory.CreateBuilder()
   .WithDefaultClientIdGenerator()
   .UseTcp(endPoint.Port)
   .Build();
await broker.StartAsync();

await using var scheduler = JobSchedulerBuilder.Create().UseTcp(endPoint).Build();
await scheduler.StartAsync();

// 2. Worker hosting a source-generated [GeneratedJobHandler]
await using var worker = JobWorkerBuilder.Create()
   .WithWorkerId("worker-01")
   .WithMaxConcurrency(4)
   .RegisterGeneratedHandlerWithResult<ImageResizeJobHandler, ImageResizeArgs, ImageResizeResult>()
   .UseTcp(endPoint)
   .Build();
await worker.StartAsync();

// 3. Producer Client enqueuing a typed job and streaming live progress
await using var client = JobClientBuilder.Create().UseTcp(endPoint).Build();
await client.ConnectAsync();

var enqueueResult = await client.EnqueueGeneratedWithResultAsync<ImageResizeJobHandler, ImageResizeArgs, ImageResizeResult>(
   new ImageResizeArgs("hero.png", 1920, 1080));

if (enqueueResult.HasValue)
{
   await foreach (var update in client.WatchJobStatusAsync(enqueueResult.Success.JobId))
   {
      Console.WriteLine($"{update.Status,-10} | {update.ProgressPercent,3}% | {update.Message}");

      if (update is { Status: JobStatus.Succeeded, ResultPayload: not null })
      {
         var output = client.Options.Serializer.Deserialize<ImageResizeResult>(update.ResultPayload);
         Console.WriteLine($"Completed: {output?.OutputPath}");
      }
   }
}

await broker.StopAsync();

public sealed record ImageResizeArgs(string FileName, int Width, int Height);
public sealed record ImageResizeResult(string OutputPath, long OutputBytes);

[GeneratedJobHandler("media.image.resize", Queue = "media")]
public sealed partial class ImageResizeJobHandler : IJobHandlerWithResult<ImageResizeArgs, ImageResizeResult>
{
   public async ValueTask<ImageResizeResult> ExecuteAsync(
      IJobExecutionContext<ImageResizeArgs> context,
      CancellationToken ct = default)
   {
      await context.ReportProgressAsync(50, $"Resizing {context.Arguments.FileName}...", ct);
      return new ImageResizeResult($"/cdn/{context.Arguments.Width}x{context.Arguments.Height}_{context.Arguments.FileName}.webp", 148_920);
   }
}
```

> [!TIP]
> In multi-process clusters, each service installs only its role package (`Beskar.Mqtt.Server`, `Beskar.Jobs.Scheduler`, `Beskar.Jobs.Worker`, or `Beskar.Jobs.Client`). For **NativeAOT** deployments, pass your `JsonSerializerContext` via `.UseJsonContext(AppJsonContext.Default)` on the Scheduler, Worker, and Client builders.

---

## API Overview

### Low-Level Transports

The core library features protocol-agnostic, low-level interfaces:
* `INetworkListener` - Server listener that accepts incoming connections and manages sessions.
* `INetworkClient` - Client that initiates connections (via `EndPoint`, `host`/`port`, or `Uri`) and manages sessions.
* `INetworkSession` - Represents a single connection between a client and server.
* `INetworkStream` - Exposes the duplex `System.IO.Pipelines` transport across TCP, WebSockets, QUIC, UDP, UDS, Named Pipes, or Memory.

Because these interfaces are low-level, your application controls its own accept loops, read/write tasks, and session supervision.

> [!IMPORTANT]
> **Client Transport Optimization (Low-Level APIs)**
> When instantiating `TcpNetworkClient`, `WsNetworkClient`, `QuicNetworkClient`, `UdsNetworkClient`, or `NamedPipeNetworkClient` directly with custom options, the underlying `IoQueueCount` (defined on `BaseTransportOptions` for `SocketTransportOptions` and `StreamTransportOptions`) is optimized for servers and defaults to `Environment.ProcessorCount`.
>
> For **client-side applications**, explicitly set `IoQueueCount` to **`1`** on the nested queue options (for example, `options.StreamOptions.IoQueueCount = 1` and `options.SocketOptions.IoQueueCount = 1`). Since a client typically manages a single connection, this prevents allocating idle IO queues and memory pools, significantly reducing unmanaged and pinned memory usage. High-level factories such as `MqttClientFactory` and `ResilientClientFactory` apply this automatically.

For more details, see the [Basics Documentation](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Documentation/Basics).

### High-Level Managed APIs

* **Fully Managed MQTT Broker & Client**: Handles connection lifecycles, sessions, persistence, QoS flows, and `IAsyncEnumerable<T>` subscription streaming automatically.
* **Resilient Client & Server**: Event-driven `ResilientClient<TFrame>` and `ResilientServer<TFrame>` wrappers handling transient disconnect supervision, automatic keep-alive pings/pongs with live RTT tracking, control handshakes, challenge-response authentication, and custom framing protocols.
* **Distributed Raft Consensus Engine**: `RaftNode` supporting leader elections, quorum log commits, file-backed crash-safe WAL (`FileRaftLogStorage`), snapshotting/compaction, and transport independence.
* **Datagram Multi-Channel UDP Engine**: `DatagramHost` supporting 5 channel delivery modes (`0..63`), poll or async event dispatch, AEAD + cookie handshake, congestion control, and single-socket NAT hole punching.
* **Distributed Jobs**: `JobScheduler`, `JobWorker`, and `JobClient` orchestrating Cron schedules, DAG continuations, retries, LWT crash recovery, and live progress streams over MQTT.

See the [Resilient](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Resilient/Overview.md), [MQTT](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Mqtt/PubSub.md), [Raft](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Raft/Overview.md), [Datagram](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Datagram/Overview.md), and [Jobs](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Jobs/Overview.md) guides for deep dives.

---

## Roslyn Source Generators

`Beskar.Networking` ships three incremental Roslyn Source Generators to shift reflection, serialization boilerplate, and string formatting overhead to compile time (all verified for strict consumer compiler settings and incremental cacheability):

* **`[GenerateFramingProtocol]` (`FramingProtocolGenerator`)** *(bundled in `Beskar.Networking.Protocol`)*: Compile-time generation of zero-allocation binary wire framing readers and writers (`TryRead`, `TryWrite`, `GetEncodedLength`, `WriteTo`).
* **`[GeneratedMqttTopic]` (`MqttTopicGenerator`)** *(bundled in `Beskar.Mqtt.Common`)*: Compile-time MQTT topic template validation, zero-allocation topic matching (`IsMatch`), and `ReadOnlySpan<byte>` UTF-8 publishing overloads.
* **`[GeneratedJobHandler]` (`BeskarJobGenerator`)** *(bundled in `Beskar.Jobs.Common`)*: Compile-time typed job metadata, queue routing descriptors, worker registration helpers, and strongly-typed `JobClient` enqueue/continuation extensions without magic strings.

---

## Transport Comparison

Swap underlying transports dynamically without altering high-level business logic:

| Transport | Encryption | Target Scope | Best For |
| :--- | :---: | :---: | :--- |
| **Named Pipes** | OS Native | Local IPC | Extremely fast Windows/Linux local process communication |
| **Unix Domain Sockets (UDS)** | OS Native | Local IPC | Ultra-low latency Linux/Unix inter-process communication |
| **TCP** | TLS 1.2/1.3 | LAN / WAN | Standard high-throughput client-server networking |
| **WebSockets (WS/WSS)** | TLS / SSL | Web / Firewall | Browser clients, proxies, and firewall-friendly duplex streaming |
| **QUIC** | Encrypted | Mobile / WAN | Multiplexed UDP-based connections with zero head-of-line blocking |
| **UDP** | Manual | LAN / Virtual | High-frequency datagram messaging & virtual session multiplexing |
| **Memory** | N/A | In-Process | Ultra-fast unit testing, mocking, and in-process communication |

> [!CAUTION]
> **Security Warning - Do Not Send Confidential Data Over UDP (`Transports.Udp` / `Beskar.Networking.Datagram`)**
>
> Never transmit confidential information, passwords, auth credentials, financial/payment data, or sensitive personal data (PII) over `Beskar.Networking.Transports.Udp` or `Beskar.Networking.Datagram`.
> Raw UDP is unencrypted, and `Beskar.Networking.Datagram`'s built-in AEAD/ECDH handshake is designed for real-time game/telemetry traffic (anti-tampering, casual sniffing, anti-amplification) rather than formally audited TLS/DTLS PKI security. For confidential or regulated data, always use **TCP with TLS**, **WSS**, or **QUIC**.

---

## Examples

Browse all runnable examples in the [**Examples Folder**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples) or expand a category below:

<details>
<summary><b>Bare-Metal & Multi-Transport Chat (5 projects)</b></summary>

- [**Bare-Metal QuickStart**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Simple/Beskar.Bare.QuickStart): Minimal TCP listener and client exchanging raw bytes over `System.IO.Pipelines`.
- [**Simple Ping-Pong Message (Bare-metal)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Simple/Beskar.Bare.PingPongMessage): Low-level TCP listener binding, client connection, and length-prefixed framing over `System.IO.Pipelines`.
- [**Advanced Multi-Transport Chat Application**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Advanced): Unified chat system running concurrently on TCP (9000), WebSockets (11000), and QUIC (12000):
  - [**Common**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Advanced/Beskar.Adv.Chat.Common): Shared packet serialization and custom packet framing utilities.
  - [**Server**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Advanced/Beskar.Adv.Chat.Server): Unified `ChatServerBuilder` accepting sessions across TCP, WebSockets, and QUIC.
  - [**Client**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Advanced/Beskar.Adv.Chat.Client): Interactive console client connecting via TCP, WS, or QUIC with chat history replay.

</details>

<details>
<summary><b>MQTT v3.1.1 & v5.0 Examples (14 projects)</b></summary>

All projects live in [**Examples/Mqtt**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt):

- [**QuickStart**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt/Beskar.Mqtt.Example.QuickStart): Minimal in-process MQTT v5.0 broker, subscriber, and publisher over TCP.
- [**Simple Publish-Subscribe**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt/Beskar.Mqtt.Example.SimplePubSub): Broker startup with publisher and subscriber clients over TCP using MQTT v5.0.
- [**Generated Pub-Sub (Source Generator)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt/Beskar.Mqtt.Example.GeneratedPubSub): Compile-time validated topics with `[GeneratedMqttTopic]` and zero-allocation publishing.
- [**Quality of Service (QoS) Levels**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt/Beskar.Mqtt.Example.QosLevels): QoS 0 (At Most Once), QoS 1 (At Least Once), and QoS 2 (Exactly Once) with wildcard topic filters.
- [**Authentication (v3 & v5 Challenges)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt/Beskar.Mqtt.Example.Authentication): Username/password validation for MQTT v3.1.1 and challenge-response auth for MQTT v5.0.
- [**Client Reconnection & Event Handling**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt/Beskar.Mqtt.Example.Reconnection): Connection status events and automatic reconnection loops.
- [**Disconnection Safety & Persistence**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt/Beskar.Mqtt.Example.DisconnectionSafety): Persistent sessions, retained message JSON persistence, and crash-safe client offline queuing.
- [**Last Will and Testament (LWT)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt/Beskar.Mqtt.Example.LastWill): Automatic Will delivery on ungraceful disconnects vs graceful shutdowns.
- [**User Properties (Metadata)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt/Beskar.Mqtt.Example.UserProperties): Custom MQTT v5.0 metadata headers such as distributed trace context spans.
- [**Topic Aliases (Bandwidth Optimization)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt/Beskar.Mqtt.Example.TopicAliases): Negotiating short integer topic aliases to cut packet overhead.
- [**Acknowledged Publish (Request-Response)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt/Beskar.Mqtt.Example.AcknowledgedPublish): Application-level request-response using `ResponseTopic` and `CorrelationData`.
- [**JSON Async Streaming (`await foreach`)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt/Beskar.Mqtt.Example.JsonStreaming): Pull-based `IAsyncEnumerable<T>` consumption with auto re-subscription and `WaitForJsonMessageAsync`.
- [**MessagePack Custom Decoder Streaming**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt/Beskar.Mqtt.Example.MessagePackStreaming): Binary IoT telemetry streaming via custom `IMqttPayloadDecoder<T>` and wildcard filtering.
- [**Node Registry (Retained Announcements & LWT Cleanup)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Mqtt/Beskar.Mqtt.Example.NodeRegistry): Distributed node registry using retained JSON announcements paired with retained empty-payload LWT cleanup.

</details>

<details>
<summary><b>Resilient Managed Engine Examples (6 projects)</b></summary>

All projects live in [**Examples/Resilient**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Resilient):

- [**QuickStart**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Resilient/Beskar.Resilient.QuickStart): Minimal `ResilientServer` and auto-reconnecting `ResilientClient` ping-pong over TCP.
- [**Resilient Chat Application**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Resilient): Complete chat system using `BeskarPacket` framing and JSON serialization:
  - [**Common**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Resilient/Beskar.Resilient.Chat.Common): Shared payloads and `IResilientSerializer` implementation.
  - [**Server**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Resilient/Beskar.Resilient.Chat.Server): `ResilientServer<BeskarPacket>` tracking and broadcasting chat messages over TCP port 9000.
  - [**Client**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Resilient/Beskar.Resilient.Chat.Client): Auto-reconnecting interactive chat client over `ResilientClient<BeskarPacket>`.
- [**Simple Ping-Pong**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Resilient/Beskar.Resilient.PingPong): Basic ping-pong exchange using default framing over TCP port 9001.
- [**Authentication Challenge-Response**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Resilient/Beskar.Resilient.Authentication): Pre-handshake HMAC-SHA256 challenge-response verification showing both success and server-denial cases.

</details>

<details>
<summary><b>Raft Consensus Examples (6 projects)</b></summary>

All projects live in [**Examples/Raft**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Raft):

- [**QuickStart (Embedded / Single-Node)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Raft/Beskar.Raft.Example.QuickStart): `RaftNode`, `IRaftStateMachine`, lifecycle events, and command proposals.
- [**Distributed Key-Value Store**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Raft/Beskar.Raft.Example.KeyValueStore): 3-node replicated key-value store with `PUT` and `DEL` mutations over in-memory transport.
- [**Multi-Node TCP Cluster**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Raft/Beskar.Raft.Example.TcpCluster): 3-node cluster communicating over real TCP sockets (`11051`, `11052`, `11053`).
- [**Persistent Storage & Recovery**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Raft/Beskar.Raft.Example.PersistentStorage): Crash-safe disk persistence using `FileRaftLogStorage` (`metadata.bin` + `raft.log`) and full restart recovery.
- [**Leader Failover & Reinstallation**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Raft/Beskar.Raft.Example.LeaderFailoverRejoin): Leader crash, quorum re-election, partitioned commits, node revival, and automatic catch-up.
- [**Log Compaction & Snapshotting**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Raft/Beskar.Raft.Example.SnapshotCompaction): `TakeSnapshotAsync` / `RestoreSnapshotAsync`, log truncation, and snapshot-based state restoration.

</details>

<details>
<summary><b>Datagram Reliable UDP Examples (4 projects)</b></summary>

All projects live in [**Examples/Datagram**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Datagram):

- [**Multi-Peer Server & Channels (Beginner)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Datagram/Beskar.Datagram.Example.MultiPeerServer): Multi-peer `DatagramHost` with handshake metadata validation, per-peer tags, mixed reliable/unreliable channels, and filtered broadcasting.
- [**Co-op Match Lobby (Intermediate)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Datagram/Beskar.Datagram.Example.CoopMatchLobby): All 5 delivery modes under simulated WAN chaos, 16 KB multi-MTU fragmentation, `SendTo` subsets, NAT endpoint migration, adaptive congestion, clock sync, `DatagramMetrics`, and NAT hole punching via `DatagramRendezvousServer`.
- [**Console Arena Game (Intermediate-Advanced)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Datagram/Beskar.Datagram.Example.ArenaGame): Playable 30 Hz terminal listen-server & UDP client arena game with AEAD + PSK encryption across 4 channel delivery modes plus an automated `demo` mode.
- [**2D Arena Game (Advanced - Windows)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Datagram/Beskar.Datagram.Example.ArenaGame2D): 60 Hz WinForms 2D multiplayer arena showcasing client-side prediction, server reconciliation, snapshot interpolation, 6x redundant input bundles, bounded hitbox-rewind lag compensation, and live fault injection.

</details>

<details>
<summary><b>Distributed Job Scheduling & Execution Examples (9 projects)</b></summary>

All projects live in [**Examples/Jobs**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Jobs):

- [**QuickStart (In-Process Cluster)**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Jobs/Beskar.Jobs.Example.QuickStart): In-process broker, `JobScheduler`, `JobWorker`, and `JobClient` with `[GeneratedJobHandler]` and `WatchJobStatusAsync`.
- [**Source-Generated Handlers & Chained Continuations**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Jobs/Beskar.Jobs.Example.GeneratedContinuations): Type-safe multi-worker continuation chains without string literals.
- [**Cron Schedules & DAG Continuation Workflows**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Jobs/Beskar.Jobs.Example.CronAndWorkflows): 3-stage ETL continuation pipeline (`Extract` -> `Transform` -> `Publish`) alongside recurring Cron/interval schedules (`ScheduleRecurringAsync`) with overlap protection.
- [**Retries, Cooperative Cancellation & LWT Failover**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Jobs/Beskar.Jobs.Example.ResilienceAndFailover): Automatic backoff retries on transient failures and mid-flight cooperative cancellation (`CancelJobAsync`).
- [**Multi-Process Distributed Cluster**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Jobs/Distributed): Complete multi-process deployment over TCP:
  - [**Common**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Jobs/Distributed/Beskar.Jobs.Example.Distributed.Common): Shared cluster endpoint config, queue constants, and typed job contracts.
  - [**Broker**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Jobs/Distributed/Beskar.Jobs.Example.Distributed.Broker): Standalone MQTT v5.0 broker handling job RPCs, retained status streams, and worker LWT crash detection.
  - [**Scheduler**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Jobs/Distributed/Beskar.Jobs.Example.Distributed.Scheduler): Standalone `JobScheduler` managing queues, Cron triggers, worker load balancing, and orphan recovery.
  - [**Worker**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Jobs/Distributed/Beskar.Jobs.Example.Distributed.Worker): Horizontally scalable `JobWorker` node hosting `[GeneratedJobHandler]` handlers.
  - [**Client**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Jobs/Distributed/Beskar.Jobs.Example.Distributed.Client): Interactive producer client scheduling Cron jobs, submitting DAG workflows, and streaming live progress.

</details>

<details>
<summary><b>Telemetry & OpenTelemetry Console (1 project)</b></summary>

- [**Telemetry & OpenTelemetry Console**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Examples/Telemetry/Beskar.Example.Telemetry): Subscribes to all native meters using `MeterListener` or OpenTelemetry exporters with a live metrics dashboard.

</details>

---

## Documentation

Browse the full [**Documentation Folder**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Documentation):

- [**Basics & Architecture**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Documentation/Basics): Core interfaces ([Abstractions](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Basics/Abstractions.md), [Transports](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Basics/Transports.md)).
- [**Resilient Guides**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Documentation/Resilient):
  - [Resilient Client & Server Overview](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Resilient/Overview.md)
  - [Challenge-Response Authentication Guide](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Resilient/Authentication.md)
  - [Custom Framing Protocol & Source Generator](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Resilient/CustomFraming.md)
  - [Server & Client Event Pipelines](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Resilient/Events.md)
- [**MQTT Guides**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Documentation/Mqtt):
  - [Subscription Streaming & Managed Subscriptions](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Mqtt/SubscriptionStreaming.md)
  - [Publish and Subscribe Guide](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Mqtt/PubSub.md)
  - [Auto-Reconnection & Client Events](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Mqtt/Reconnection.md)
  - [Disconnection Safety & Persistence](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Mqtt/DisconnectionSafety.md)
  - [Quality of Service (QoS) Levels](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Mqtt/QosLevels.md)
  - [Authentication Guide](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Mqtt/Authentication.md)
  - [Last Will and Testament (LWT)](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Mqtt/LastWill.md)
  - [Topic Source Generator](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Mqtt/TopicGenerator.md)
  - [User Properties Metadata](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Mqtt/UserProperties.md)
  - [Topic Aliases Optimization](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Mqtt/TopicAliases.md)
- [**Raft Consensus Guides**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Documentation/Raft):
  - [Raft Consensus Overview](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Raft/Overview.md)
  - [Storage & Persistence Guide](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Raft/StorageAndPersistence.md)
  - [State Machine & Proposals Guide](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Raft/StateMachineAndProposals.md)
  - [Snapshotting & Log Compaction Guide](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Raft/SnapshotAndCompaction.md)
- [**Dedicated Transport Guides**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Documentation/Transports):
  - [TCP Transport Guide](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Transports/Tcp.md)
  - [WebSocket Transport Guide](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Transports/Ws.md)
  - [QUIC Transport Guide](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Transports/Quic.md)
  - [UDP Transport Guide](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Transports/Udp.md)
  - [Unix Domain Sockets (UDS) Guide](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Transports/Uds.md)
  - [Named Pipes Guide](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Transports/NamedPipes.md)
  - [In-Memory Transport Guide](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Transports/Memory.md)
- [**Datagram (Real-Time UDP & Channels) Guides**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Documentation/Datagram):
  - [Datagram Overview & Quick Start](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Datagram/Overview.md)
  - [Delivery & Reliability Modes Guide](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Datagram/DeliveryModes.md)
- [**Distributed Job Scheduling & Execution Guides**](https://github.com/Beskar-Libraries/Beskar.Networking/tree/master/Documentation/Jobs):
  - [Distributed Jobs Overview & Architecture](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Jobs/Overview.md)
  - [Job Handlers, Source Generator & Progress Streaming](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Jobs/HandlersAndSourceGenerator.md)
  - [Cron Scheduling & DAG Continuation Workflows](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Jobs/SchedulingAndWorkflows.md)
  - [Worker Routing, Retries, Cancellation & LWT Failover](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Jobs/WorkerRoutingAndResilience.md)
  - [Job Storage & Custom Database Persistence](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Jobs/StorageAndPersistence.md)
- [**Telemetry Meters Reference**](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/Documentation/Telemetry/Meters.md): Reference of all OpenTelemetry and `System.Diagnostics.Metrics` meters, instruments, types, units, and descriptions across MQTT, Resilient, and Transports.

---

## Performance Benchmarks

<a href="https://www.http-arena.com/#scope=ws&type=emerging,experimental,flagship&tuned=0">
  <img src="https://cdn.jsdelivr.net/gh/MDA2AV/httparena-badge/wordmark.svg" alt="Benchmarked by HttpArena" height="44">
</a>

Engineered from the ground up for maximum throughput and minimum allocation overhead.

> [!NOTE]
> **Computer Specs:**<br/>
> CPU: AMD Ryzen 9 7950X3D, Memory: 64 GB DDR5
>
> **Method:** Payload does not include protocol, Local Loopback Benchmark<br/>
> **Note:** Benchmarks are subject to change as the library evolves.

| Transport / Protocol | Clients | Payload Size | Throughput | Bandwidth |
| :--- | :---: | :---: | :--- | :--- |
| **TCP** (No TLS) | 20 | 128 bytes | 10,805,651 packets/s | 1,319.05 MB/s |
| **TCP** (No TLS) | 20 | 512 bytes | 7,355,303 packets/s | 3,591.46 MB/s |
| **WebSockets (WS)** (No TLS) | 20 | 128 bytes | 10,784,817 packets/s | 1,316.51 MB/s |
| **WebSockets (WS)** (No TLS) | 20 | 512 bytes | 6,968,596 packets/s | 3,402.63 MB/s |
| **QUIC** | 20 | 128 bytes | 3,503,372 packets/s | 427.66 MB/s |
| **QUIC** | 20 | 512 bytes | 954,711 packets/s | 466.17 MB/s |
| **MQTT** (TCP - No TLS) | 20 | 128 bytes | 918,794.17 msg/s | 112.16 MB/s |
| **MQTT** (TCP - No TLS) | 20 | 512 bytes | 674,086.45 msg/s | 329.14 MB/s |
| **UDP** | 20 | 128 bytes | 3,480,517 packets/s | 424.87 MB/s |
| **UDP** | 20 | 512 bytes | 801,432 packets/s | 391.32 MB/s |
| **Unix Domain Sockets (UDS)** | 20 | 128 bytes | 11,993,784 packets/s | 1,464.08 MB/s |
| **Unix Domain Sockets (UDS)** | 20 | 512 bytes | 9,487,101 packets/s | 4,632.37 MB/s |
| **Named Pipes** | 20 | 128 bytes | 12,777,198 packets/s | 1,559.72 MB/s |
| **Named Pipes** | 20 | 512 bytes | 5,739,487 packets/s | 2,802.48 MB/s |
| **Memory** | 20 | 128 bytes | 8,388,522 packets/s | 1,023.99 MB/s |
| **Memory** | 20 | 512 bytes | 7,728,970 packets/s | 3,773.91 MB/s |

---

## License

Beskar.Networking is free, source-available software licensed under the [MIT + No Capture License (MITNC-1.1)](https://github.com/Beskar-Libraries/Beskar.Networking/blob/master/LICENSE.md).

Disclaimer: Beskar.Networking is an independent, free, source-available software project and is not affiliated with, endorsed by, or sponsored by The Walt Disney Company or Lucasfilm Ltd.
