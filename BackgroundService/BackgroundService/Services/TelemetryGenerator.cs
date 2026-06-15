using BackgroundService.Interfaces;
using BackgroundService.Interfaces.Devices;
using MongoDB.Bson;

namespace BackgroundService.Services
{
    public class TelemetryGenerator : ITelemetryGenerator
    {
        private readonly IMotorService _motorService;
        private readonly IPumpService _pumpService;
        private readonly IInverterService _inverterService;
        private readonly IBessService _bessService;
        private readonly ITransformerService _transformerService;

        public TelemetryGenerator(
            IMotorService motorService,
            IPumpService pumpService,
            IInverterService inverterService,
            IBessService bessService,
            ITransformerService transformerService)
            {
                _motorService = motorService;
                _pumpService = pumpService;
                _inverterService = inverterService;
                _bessService = bessService;
                _transformerService = transformerService;
            }

        public List<BsonDocument> GenerateTelemetry(DateTime now)
        {
            return new()
            {
                _motorService.GenerateTelemetry(now),
                _pumpService.GenerateTelemetry(now),
                _inverterService.GenerateTelemetry(now),
                _bessService.GenerateTelemetry(now),
                _transformerService.GenerateTelemetry(now)
            };
        }
    } 
}