using BackgroundService.Services.Devices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MongoDB.Bson;

namespace TestsMS
{
    [TestClass]
    public class InverterServiceTests
    {
        [TestMethod]
        public void GenerateTelemetry_ReturnsCorrectDocument()
        {
            // Arrange
            var service = new InverterService();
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

            Assert.AreEqual("inv_solar_02", metadata["deviceId"].AsString);
            Assert.AreEqual("inverter", metadata["type"].AsString);
            Assert.AreEqual("Solar_Field_1", metadata["location"].AsString);

            // metrics
            var metrics = result["metrics"].AsBsonDocument;

            Assert.IsTrue(metrics.Contains("voltage_dc"));
            Assert.IsTrue(metrics.Contains("current_dc"));
            Assert.IsTrue(metrics.Contains("power_ac"));
            Assert.IsTrue(metrics.Contains("temperature"));
        }
    }
}