using System;
using System.Collections.Generic;
using System.Text;

namespace Extractor.Interface
{
    public interface IRabbitMqConsumerService
    {
        Task StartConsumingAsync();
    }
}
