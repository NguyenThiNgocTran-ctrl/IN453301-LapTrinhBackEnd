using System.Text.Json;
using Confluent.Kafka;
using Npgsql;

namespace EduHub.EmailWorker;

/// <summary>
/// Consumes registration-created and "sends" the confirmation email (writes a log line).
/// Delivery is at-least-once, so the handler must be idempotent.
/// </summary>
public sealed class EmailWorker(IConfiguration config, NpgsqlDataSource db, ILogger<EmailWorker> log)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Consume() blocks the thread; leave the host startup path first.
        await Task.Yield();

        var topic = config["Kafka:Topic"] ?? "registration-created";
        var cfg = new ConsumerConfig
        {
            BootstrapServers = config["Kafka:BootstrapServers"] ?? "localhost:9092",
            GroupId = config["Kafka:GroupId"] ?? "email-service",
            EnableAutoCommit = false,
            AutoOffsetReset = AutoOffsetReset.Earliest,
        };

        using var consumer = new ConsumerBuilder<string, string>(cfg).Build();
        consumer.Subscribe(topic);
        log.LogInformation("EmailWorker started: group={GroupId}, topic={Topic}", cfg.GroupId, topic);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string> r;
                try
                {
                    r = consumer.Consume(stoppingToken);
                }
                catch (ConsumeException ex)
                {
                    log.LogError(ex, "Kafka consume error: {Reason}", ex.Error.Reason);
                    await Task.Delay(1000, stoppingToken);
                    continue;
                }

                var evt = JsonSerializer.Deserialize<RegistrationCreated>(r.Message.Value, JsonSerializerOptions.Web);
                if (evt is not null)
                    await HandleAsync(evt, stoppingToken);

                consumer.Commit(r);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
        finally
        {
            consumer.Close();
        }
    }

    private async Task HandleAsync(RegistrationCreated evt, CancellationToken ct)
    {
        await using var conn = await Database.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(
            "INSERT INTO email_log (registration_id) VALUES (@id) ON CONFLICT (registration_id) DO NOTHING", conn);
        cmd.Parameters.AddWithValue("id", evt.RegistrationId);

        var inserted = await cmd.ExecuteNonQueryAsync(ct);
        if (inserted == 0)
        {
            log.LogInformation("Bỏ qua sự kiện trùng: registrationId={RegistrationId}", evt.RegistrationId);
            return;
        }

        log.LogInformation("Gửi email xác nhận: registrationId={RegistrationId} tới {Email}, khoá \"{CourseTitle}\"",
            evt.RegistrationId, evt.MemberEmail, evt.CourseTitle);
    }

    private NpgsqlDataSource Database => db;
}