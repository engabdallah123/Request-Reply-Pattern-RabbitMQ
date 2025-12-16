using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Configuration;
using System.Text;
using System.Threading.Tasks;

namespace Server
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Server is Running...");

            var configuraton = new ConfigurationBuilder().
                                SetBasePath(AppContext.BaseDirectory)
                                .AddJsonFile("appsettings.json",optional:false,reloadOnChange:true)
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

            // Request Queue Declaration , اللي هيرد علي كلينت       
             await channel.QueueDeclareAsync(queue: rabbitMQSetting.RequestQueueName, exclusive: false);

            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (sender, arg) =>
            {
                var body = arg.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                Console.WriteLine($"Server Received From Client: {message}");
                // Reply to Client
                var replyMessage = "Hello from Server!";
                var replyBody = Encoding.UTF8.GetBytes(replyMessage);
                await channel.BasicPublishAsync(
                    exchange: "",
                    routingKey: arg.BasicProperties.ReplyTo,
                    body: replyBody
                );
                await Task.CompletedTask;
            };

            await channel.BasicConsumeAsync(
                queue: rabbitMQSetting.RequestQueueName,
                autoAck: true,
                consumer: consumer
            );


            Console.ReadLine();

        }
    }
}
