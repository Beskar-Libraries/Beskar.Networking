using System.Net;
using Beskar.Jobs.Client;
using Beskar.Jobs.Common.Enums;
using Beskar.Jobs.Common.Models;
using Beskar.Jobs.Common.Serialization;
using Beskar.Jobs.Scheduler;
using Beskar.Jobs.Worker;
using Beskar.Mqtt.Server;
using Beskar.Networking.Transports.Tcp;

namespace Beskar.Jobs.Tests;

[NotInParallel]
public sealed class JsonJobPayloadSerializerAotTests
{
   [Test]
   public async Task DefaultAotRoundTripsAllBuiltInControlModels()
   {
      var serializer = JsonJobPayloadSerializer.DefaultAot;

      var enqueueReq = new EnqueueJobRequest
      {
         JobId = "job-1",
         JobType = "math.multiply",
         Queue = "compute",
         Payload = [1, 2, 3],
         MaxAttempts = 5,
         Metadata = new Dictionary<string, string> { ["trace"] = "abc" }
      };
      var enqueueReqBack = serializer.Deserialize<EnqueueJobRequest>(serializer.Serialize(enqueueReq));
      await Assert.That(enqueueReqBack).IsNotNull();
      await Assert.That(enqueueReqBack?.JobId).IsEqualTo("job-1");
      await Assert.That(enqueueReqBack?.Metadata?["trace"]).IsEqualTo("abc");

      var enqueueResp = new EnqueueJobResponse
      {
         Accepted = true,
         JobId = "job-1",
         InitialStatus = JobStatus.Enqueued,
         ScheduledAtUtc = DateTimeOffset.UnixEpoch
      };
      var enqueueRespBack = serializer.Deserialize<EnqueueJobResponse>(serializer.Serialize(enqueueResp));
      await Assert.That(enqueueRespBack?.Accepted).IsTrue();

      var cancelCmd = new JobCancelCommand { JobId = "job-1", Reason = "timeout" };
      var cancelBack = serializer.Deserialize<JobCancelCommand>(serializer.Serialize(cancelCmd));
      await Assert.That(cancelBack?.Reason).IsEqualTo("timeout");

      var dispatchReq = new JobDispatchRequest
      {
         JobId = "job-1",
         JobType = "math.multiply",
         Queue = "compute",
         Payload = [4, 5],
         Attempt = 1,
         MaxAttempts = 3
      };
      var dispatchReqBack = serializer.Deserialize<JobDispatchRequest>(serializer.Serialize(dispatchReq));
      await Assert.That(dispatchReqBack?.Attempt).IsEqualTo(1);

      var dispatchResp = new JobDispatchResponse
      {
         Accepted = true,
         JobId = "job-1",
         WorkerId = "w-1"
      };
      var dispatchRespBack = serializer.Deserialize<JobDispatchResponse>(serializer.Serialize(dispatchResp));
      await Assert.That(dispatchRespBack?.WorkerId).IsEqualTo("w-1");

      var statusUpdate = new JobStatusUpdate
      {
         JobId = "job-1",
         JobType = "math.multiply",
         Status = JobStatus.Succeeded,
         ProgressPercent = 100,
         ResultPayload = [9, 8]
      };
      var statusBack = serializer.Deserialize<JobStatusUpdate>(serializer.Serialize(statusUpdate));
      await Assert.That(statusBack?.Status).IsEqualTo(JobStatus.Succeeded);

      var workerEvent = new JobWorkerEvent
      {
         JobId = "job-1",
         WorkerId = "w-1",
         EventType = "completed",
         Attempt = 1
      };
      var workerEventBack = serializer.Deserialize<JobWorkerEvent>(serializer.Serialize(workerEvent));
      await Assert.That(workerEventBack?.EventType).IsEqualTo("completed");

      var recurringReq = new ScheduleRecurringJobRequest
      {
         RecurringJobId = "rec-1",
         CronExpression = "@every 5s",
         JobType = "math.multiply"
      };
      var recurringReqBack = serializer.Deserialize<ScheduleRecurringJobRequest>(serializer.Serialize(recurringReq));
      await Assert.That(recurringReqBack?.CronExpression).IsEqualTo("@every 5s");

      var recurringResp = new ScheduleRecurringJobResponse
      {
         Accepted = true,
         RecurringJobId = "rec-1"
      };
      var recurringRespBack = serializer.Deserialize<ScheduleRecurringJobResponse>(serializer.Serialize(recurringResp));
      await Assert.That(recurringRespBack?.Accepted).IsTrue();

      var heartbeat = new WorkerHeartbeatPayload
      {
         WorkerId = "w-1",
         IsOnline = true,
         Queues = ["compute"],
         SupportedJobTypes = ["math.multiply"],
         MaxConcurrency = 4
      };
      var heartbeatBack = serializer.Deserialize<WorkerHeartbeatPayload>(serializer.Serialize(heartbeat));
      await Assert.That(heartbeatBack?.MaxConcurrency).IsEqualTo(4);

      var primitiveBack = serializer.Deserialize<string>(serializer.Serialize("hello-aot"));
      await Assert.That(primitiveBack).IsEqualTo("hello-aot");
   }

   [Test]
   public async Task DefaultAotThrowsNotSupportedForUnregisteredUserType()
   {
      var serializer = JsonJobPayloadSerializer.DefaultAot;

      await Assert.That(() => serializer.Serialize(new UnregisteredJobDto("x")))
         .Throws<NotSupportedException>();
   }

   [Test]
   public async Task DefaultSerializerPreservesJitReflectionFallbackForUnregisteredUserType()
   {
      var serializer = JsonJobPayloadSerializer.Default;
      var bytes = serializer.Serialize(new UnregisteredJobDto("fallback-ok"));
      var decoded = serializer.Deserialize<UnregisteredJobDto>(bytes);

      await Assert.That(decoded).IsNotNull();
      await Assert.That(decoded?.Value).IsEqualTo("fallback-ok");
   }

   [Test]
   public async Task UseJsonContextExecutesTypedJobEndToEndWithoutReflection()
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
         var endPoint = (IPEndPoint)listener.LocalAddress;

         await using var scheduler = JobSchedulerBuilder.Create()
            .WithTickInterval(TimeSpan.FromMilliseconds(20))
            .UseJsonContext()
            .UseTcp(endPoint)
            .Build();

         await using var worker = JobWorkerBuilder.Create()
            .WithWorkerId("aot-worker-1")
            .SubscribeQueue("compute")
            .UseJsonContext(AotJobsTestJsonContext.Default)
            .RegisterHandlerWithResult<MultiplyJobArgs, MultiplyJobResult>(
               "math.aot.multiply",
               (ctx, _) => ValueTask.FromResult(new MultiplyJobResult(ctx.Arguments.A * ctx.Arguments.B, ctx.WorkerId)))
            .UseTcp(endPoint)
            .Build();

         await using var client = JobClientBuilder.Create()
            .UseJsonContext(AotJobsTestJsonContext.Default)
            .UseTcp(endPoint)
            .Build();

         await scheduler.StartAsync();
         await worker.StartAsync();
         await client.ConnectAsync();

         var enqueue = await client.EnqueueAsync("math.aot.multiply", new MultiplyJobArgs(8, 9), queue: "compute");
         if (!enqueue.HasValue)
         {
            throw new InvalidOperationException(enqueue.Error.Detail);
         }

         await Assert.That(enqueue.Success.Accepted).IsTrue();

         var result = await client.WaitForJobResultAsync<MultiplyJobResult>(enqueue.Success.JobId, TimeSpan.FromSeconds(10));
         if (!result.HasValue)
         {
            throw new InvalidOperationException(result.Error.Detail);
         }

         await Assert.That(result.Success.Product).IsEqualTo(72);
         await Assert.That(result.Success.WorkerId).IsEqualTo("aot-worker-1");
      }
      finally
      {
         await broker.StopAsync();
      }
   }

   private sealed record UnregisteredJobDto(string Value);
}
