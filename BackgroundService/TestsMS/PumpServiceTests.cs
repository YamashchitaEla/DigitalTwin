using BackgroundService.Services.Devices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MongoDB.Bson;

namespace TestsMS
{
    [TestClass]
    public class PumpServiceTests
    {
        [TestMethod]
        public void GenerateTelemetry_ReturnsCorrectDocument()
        {
            // Arrange
            var service = new PumpService();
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

            Assert.AreEqual("pump_01", metadata["deviceId"].AsString);
            Assert.AreEqual("pump", metadata["type"].AsString);
            Assert.AreEqual("Sector_A", metadata["location"].AsString);

            // metrics
            var metrics = result["metrics"].AsBsonDocument;

            Assert.IsTrue(metrics.Contains("flow_rate"));
            Assert.IsTrue(metrics.Contains("inlet_pressure"));
            Assert.IsTrue(metrics.Contains("outlet_pressure"));
            Assert.IsTrue(metrics.Contains("cavitation_index"));
        }
    }
}