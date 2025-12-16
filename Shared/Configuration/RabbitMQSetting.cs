using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Configuration
{
    public class RabbitMQSetting
    {
        public string Server { get; set; }
        public string UserName { get; set; }
        public string Password { get; set; }
        public string RequestQueueName { get; set; }

    }
}
