using BackgroundService.Services;
using BackgroundService.Interfaces.Devices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using MongoDB.Bson;
using System;
using System.Collections.Generic;

namespace TestsMS
{
    [TestClass]
    public class TelemetryGeneratorTests
    {
        [TestMethod]
        public void GenerateTelemetry_ReturnsAllDeviceData()
        {
            // Arrange
            var motorMock = new Mock<IMotorService>();
            var pumpMock = new Mock<IPumpService>();
            var inverterMock = new Mock<IInverterService>();
            var bessMock = new Mock<IBessService>();
            var transformerMock = new Mock<ITransformerService>();

            var now = DateTime.UtcNow;

            // При виклику GenerateTelemetry створити...
            motorMock.Setup(x => x.GenerateTelemetry(now)).Returns(new BsonDocument("motor", 1));
            pumpMock.Setup(x => x.GenerateTelemetry(now)).Returns(new BsonDocument("pump", 2));
            inverterMock.Setup(x => x.GenerateTelemetry(now)).Returns(new BsonDocument("inverter", 3));
            bessMock.Setup(x => x.GenerateTelemetry(now)).Returns(new BsonDocument("bess", 4));
            transformerMock.Setup(x => x.GenerateTelemetry(now)).Returns(new BsonDocument("transformer", 5));

            var service = new TelemetryGenerator(
                motorMock.Object,
                pumpMock.Object,
                inverterMock.Object,
                bessMock.Object,
                transformerMock.Object
            );

            // Act
            var result = service.GenerateTelemetry(now);

            // Assert
            Assert.HasCount(5, result);

            motorMock.Verify(x => x.GenerateTelemetry(now), Times.Once);
            pumpMock.Verify(x => x.GenerateTelemetry(now), Times.Once);
            inverterMock.Verify(x => x.GenerateTelemetry(now), Times.Once);
            bessMock.Verify(x => x.GenerateTelemetry(now), Times.Once);
            transformerMock.Verify(x => x.GenerateTelemetry(now), Times.Once);
        }
    }
}