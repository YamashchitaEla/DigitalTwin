using BackgroundService.Services.Devices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MongoDB.Bson;

namespace TestsMS
{
    [TestClass]
    public class BessServiceTests
    {
        [TestMethod]
        public void GenerateTelemetry_ReturnsCorrectDocument()
        {
            // Arrange
            var service = new BessService();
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

            Assert.AreEqual("bess_cell_03", metadata["deviceId"].AsString);
            Assert.AreEqual("bess", metadata["type"].AsString);
            Assert.AreEqual("Storage_Room_B", metadata["location"].AsString);

            // metrics
            var metrics = result["metrics"].AsBsonDocument;

            Assert.IsTrue(metrics.Contains("soc"));
            Assert.IsTrue(metrics.Contains("voltage"));
            Assert.IsTrue(metrics.Contains("current"));
            Assert.IsTrue(metrics.Contains("temperature"));
        }
    }
}