using Confluent.Kafka;
using RoutingService.Application.Common.Interfaces;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace RoutingService.Infrastructure.Messaging;

public class KafkaEventPublisher : IEventPublisher
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaEventPublisher> _logger;
    private readonly string _topicPrefix;

    public KafkaEventPublisher(IConfiguration configuration, ILogger<KafkaEventPublisher> logger)
    {
        _logger = logger;
        _topicPrefix = configuration["Kafka:TopicPrefix"] ?? "routing-service";

        var config = new ProducerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"],
            ClientId = "routing-service-producer",
            Acks = Acks.Leader,
            EnableIdempotence = true,
            MessageSendMaxRetries = 3,
            CompressionType = CompressionType.Snappy
        };

        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : class
    {
        try
        {
            var eventType = @event.GetType().Name;
            var topic = $"{_topicPrefix}.{eventType}";
            var message = JsonSerializer.Serialize(@event);

            var result = await _producer.ProduceAsync(
                topic,
                new Message<string, string>
                {
                    Key = Guid.NewGuid().ToString(),
                    Value = message,
                    Timestamp = new Timestamp(DateTime.UtcNow)
                },
                cancellationToken);

            _logger.LogInformation(
                "Published event {EventType} to topic {Topic} at offset {Offset}",
                eventType, topic, result.Offset);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error publishing event {EventType}", @event.GetType().Name);
            throw;
        }
    }

    public async Task PublishBatchAsync<TEvent>(IEnumerable<TEvent> events, CancellationToken cancellationToken = default) where TEvent : class
    {
        var eventsList = events.ToList();
        if (!eventsList.Any())
        {
            return;
        }

        try
        {
            var eventType = typeof(TEvent).Name;
            var topic = $"{_topicPrefix}.{eventType}";

            foreach (var @event in eventsList)
            {
                var message = JsonSerializer.Serialize(@event);
                
                _producer.Produce(
                    topic,
                    new Message<string, string>
                    {
                        Key = Guid.NewGuid().ToString(),
                        Value = message,
                        Timestamp = new Timestamp(DateTime.UtcNow)
                    },
                    deliveryReport =>
                    {
                        if (deliveryReport.Error.IsError)
                        {
                            _logger.LogError(
                                "Failed to deliver event {EventType}: {Error}",
                                eventType, deliveryReport.Error.Reason);
                        }
                    });
            }

            _producer.Flush(cancellationToken);
            
            _logger.LogInformation(
                "Published batch of {Count} {EventType} events to topic {Topic}",
                eventsList.Count, eventType, topic);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error publishing batch events {EventType}", typeof(TEvent).Name);
            throw;
        }
    }
}
