using System.Text.Json;
using Confluent.Kafka;

namespace EduHub.MiniApi.Messaging;

/// <summary>Event published after a registration has been saved (topic registration-created).</summary>
public record RegistrationCreated(
    int RegistrationId, int MemberId, string MemberEmail, int CourseId, string CourseTitle, DateTimeOffset OccurredAt);

public interface IRegistrationEventPublisher
{
    Task PublishAsync(RegistrationCreated evt, CancellationToken ct = default);
}

/// <summary>Kafka producer wrapper; register it as a singleton (one producer per process).</summary>
public sealed class KafkaRegistrationEventPublisher : IRegistrationEventPublisher, IDisposable
{
    private readonly string _topic;
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaRegistrationEventPublisher> _log;

    public KafkaRegistrationEventPublisher(IConfiguration config, ILogger<KafkaRegistrationEventPublisher> log)
    {
        _log = log;
        _topic = config["Kafka:Topic"] ?? "registration-created";

        var producerConfig = new ProducerConfig
        {
            BootstrapServers = config["Kafka:BootstrapServers"] ?? "localhost:9092",
            Acks = Acks.All,
            MessageTimeoutMs = 5000,
        };
        _producer = new ProducerBuilder<string, string>(producerConfig).Build();
    }

    public async Task PublishAsync(RegistrationCreated evt, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(evt, JsonSerializerOptions.Web);
        var message = new Message<string, string>
        {
            Key = evt.MemberId.ToString(),
            Value = json,
        };

        var result = await _producer.ProduceAsync(_topic, message, ct);
        _log.LogInformation("Published RegistrationCreated {Id} to {Topic} [partition {Partition}, offset {Offset}]",
            evt.RegistrationId, _topic, result.Partition.Value, result.Offset.Value);
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}