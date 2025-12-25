namespace TradingCardCommerce.Infrastructure.Messaging;

/// <summary>
/// Interface for message queue service.
/// This abstracts the message queue implementation (ElasticMQ/SQS).
/// Following the Dependency Inversion Principle, the interface is defined here
/// but could be implemented with any message queue provider.
/// </summary>
public interface IMessageQueueService
{
    /// <summary>
    /// Sends a message to the specified queue.
    /// </summary>
    Task SendMessageAsync(string queueName, string messageBody, CancellationToken cancellationToken = default);

    /// <summary>
    /// Receives messages from the specified queue.
    /// </summary>
    Task<List<string>> ReceiveMessagesAsync(string queueName, int maxMessages = 10, CancellationToken cancellationToken = default);
}

