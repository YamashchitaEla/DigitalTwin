using BackgroundService.Services.Devices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MongoDB.Bson;
using MongoDB.Driver;
using Moq;

namespace TestsMS
{
    [TestClass]
    public class MotorServiceTests
    {
        [TestMethod]
        public void GenerateTelemetry_ReturnsCorrectDocument()
        {
            // Arrange
            var service = new MotorService();
            var now = DateTime.UtcNow;

            // Act
            BsonDocument result = service.GenerateTelemetry(now);

            // Assert
            Assert.IsNotNull(result);

            // timestamp
            var actual = result["timestamp"].ToUniversalTime();
            var difference = Math.Abs((actual - now).TotalMilliseconds);
            Assert.AreEqual(0, difference, 1.0);

            // metadata
            var metadata = result["metadata"].AsBsonDocument;

            Assert.AreEqual("motor_01", metadata["deviceId"].AsString);
            Assert.AreEqual("motor", metadata["type"].AsString);
            Assert.AreEqual("Sector_A", metadata["location"].AsString);

            // metrics
            var metrics = result["metrics"].AsBsonDocument;

            Assert.IsTrue(metrics.Contains("temperature"));
            Assert.IsTrue(metrics.Contains("vibration"));
            Assert.IsTrue(metrics.Contains("rpm"));
            Assert.IsTrue(metrics.Contains("current"));
        }
    }
}