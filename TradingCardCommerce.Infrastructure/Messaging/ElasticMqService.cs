using Amazon.SQS;
using Amazon.SQS.Model;
using Microsoft.Extensions.Configuration;

namespace TradingCardCommerce.Infrastructure.Messaging;

/// <summary>
/// Implementation of message queue service using AWS SQS (compatible with ElasticMQ).
/// ElasticMQ is an in-memory message queue system that implements the SQS interface.
/// This service handles sending and receiving messages for domain events and async operations.
/// </summary>
public class ElasticMqService : IMessageQueueService
{
    private readonly IAmazonSQS _sqsClient;
    private readonly string _serviceUrl;

    public ElasticMqService(IAmazonSQS sqsClient, IConfiguration configuration)
    {
        _sqsClient = sqsClient;
        _serviceUrl = configuration["ElasticMQ:ServiceUrl"] ?? "http://localhost:9324";
    }

    public async Task SendMessageAsync(string queueName, string messageBody, CancellationToken cancellationToken = default)
    {
        try
        {
            // Get or create queue URL
            var queueUrl = await GetOrCreateQueueAsync(queueName, cancellationToken);

            // Send message
            var request = new SendMessageRequest
            {
                QueueUrl = queueUrl,
                MessageBody = messageBody
            };

            await _sqsClient.SendMessageAsync(request, cancellationToken);
        }
        catch (Exception ex)
        {
            // In a production system, you'd want proper logging here
            throw new InvalidOperationException($"Failed to send message to queue {queueName}", ex);
        }
    }

    public async Task<List<string>> ReceiveMessagesAsync(string queueName, int maxMessages = 10, CancellationToken cancellationToken = default)
    {
        try
        {
            var queueUrl = await GetOrCreateQueueAsync(queueName, cancellationToken);

            var request = new ReceiveMessageRequest
            {
                QueueUrl = queueUrl,
                MaxNumberOfMessages = Math.Min(maxMessages, 10), // SQS limit is 10
                WaitTimeSeconds = 0 // Short polling
            };

            var response = await _sqsClient.ReceiveMessageAsync(request, cancellationToken);

            return response.Messages.Select(m => m.Body).ToList();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to receive messages from queue {queueName}", ex);
        }
    }

    /// <summary>
    /// Gets the queue URL or creates the queue if it doesn't exist.
    /// </summary>
    private async Task<string> GetOrCreateQueueAsync(string queueName, CancellationToken cancellationToken)
    {
        try
        {
            var request = new GetQueueUrlRequest
            {
                QueueName = queueName
            };

            var response = await _sqsClient.GetQueueUrlAsync(request, cancellationToken);
            return response.QueueUrl;
        }
        catch (QueueDoesNotExistException)
        {
            // Queue doesn't exist, create it
            var createRequest = new CreateQueueRequest
            {
                QueueName = queueName
            };

            var createResponse = await _sqsClient.CreateQueueAsync(createRequest, cancellationToken);
            return createResponse.QueueUrl;
        }
    }
}

