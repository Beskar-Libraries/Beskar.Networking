using System.Text.Json.Serialization;
using Beskar.Jobs.Common.Models;

namespace Beskar.Jobs.Common.Serialization;

/// <summary>
/// Source-generated <see cref="System.Text.Json"/> serialization context for all built-in <c>Beskar.Jobs</c>
/// control protocol payloads and common primitive argument/result types.
/// </summary>
[JsonSourceGenerationOptions(
   PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
   PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(EnqueueJobRequest))]
[JsonSerializable(typeof(EnqueueJobResponse))]
[JsonSerializable(typeof(JobCancelCommand))]
[JsonSerializable(typeof(JobDispatchRequest))]
[JsonSerializable(typeof(JobDispatchResponse))]
[JsonSerializable(typeof(JobInstanceRecord))]
[JsonSerializable(typeof(JobStatusUpdate))]
[JsonSerializable(typeof(JobWorkerEvent))]
[JsonSerializable(typeof(RecurringJobRecord))]
[JsonSerializable(typeof(ScheduleRecurringJobRequest))]
[JsonSerializable(typeof(ScheduleRecurringJobResponse))]
[JsonSerializable(typeof(WorkerHeartbeatPayload))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(long))]
[JsonSerializable(typeof(double))]
[JsonSerializable(typeof(decimal))]
[JsonSerializable(typeof(Guid))]
[JsonSerializable(typeof(DateTimeOffset))]
[JsonSerializable(typeof(TimeSpan))]
[JsonSerializable(typeof(Dictionary<string, string>))]
public sealed partial class JobsJsonSerializerContext : JsonSerializerContext;
