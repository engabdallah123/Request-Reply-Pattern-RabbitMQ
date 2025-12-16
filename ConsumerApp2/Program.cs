using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Configuration;
using System.Text;

namespace Client
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Client is Running...");
            var configuraton = new ConfigurationBuilder().
                                SetBasePath(AppContext.BaseDirectory)
                                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                                .Build();

            var rabbitMQSetting = configuraton.GetSection("RabbitMQConfiguration").Get<RabbitMQSetting>();

            var factory = new ConnectionFactory
            {
                HostName = rabbitMQSetting.Server,
                UserName = rabbitMQSetting.UserName,
                Password = rabbitMQSetting.Password
            };
            var connection = await factory.CreateConnectionAsync();
            var channel = await connection.CreateChannelAsync();

            // ==> Request-Reply Pattern <==
            // Request Queue Declaration , اللي هيبعت للسيرفر
            await channel.QueueDeclareAsync(queue: rabbitMQSetting.RequestQueueName,exclusive: false);
            // Response Queue Declaration, اللي هيرد عليها السيرفر
            var replyQueue = await channel.QueueDeclareAsync(queue: "",exclusive: true);


            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (sender, arg) =>
            {
                var body = arg.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                Console.WriteLine($"Client Received From Server: {message}");
                await Task.CompletedTask;
            };

            await channel.BasicConsumeAsync(
                queue: replyQueue.QueueName,
                autoAck: true,
                consumer: consumer
            );

            var properties = new BasicProperties
            {
                ReplyTo = replyQueue.QueueName,
                CorrelationId = Guid.NewGuid().ToString()
            };
            string requestMessage = "Hello from Client!";
            var messageBody = Encoding.UTF8.GetBytes(requestMessage);
            await channel.BasicPublishAsync(
                exchange: "",
                routingKey: rabbitMQSetting.RequestQueueName,
                mandatory: false,
                basicProperties: properties,
                body: messageBody
            );

            Console.ReadLine();

        }
    }
}
