using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using MongoDB.Bson;
using MongoDB.Driver;

namespace TestsMS
{
    [TestClass]
    public class OperatingHoursServiceTests
    {
        [TestMethod]
        public async Task UpdateAsync_WhenDeviceDoesNotExist_ReturnsZeroHours()
        {
            // Arrange
            var collectionMock = new Mock<IMongoCollection<BsonDocument>>();
            var databaseMock = new Mock<IMongoDatabase>();
            var cursorMock = new Mock<IAsyncCursor<BsonDocument>>();

            cursorMock.Setup(x => x.Current)
                .Returns(new List<BsonDocument>());

            cursorMock.SetupSequence(x => x.MoveNext(It.IsAny<CancellationToken>()))
                .Returns(false);

            cursorMock.SetupSequence(x => x.MoveNextAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            collectionMock
                .Setup(x => x.FindAsync(
                    It.IsAny<FilterDefinition<BsonDocument>>(),
                    It.IsAny<FindOptions<BsonDocument, BsonDocument>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(cursorMock.Object);

            databaseMock
                .Setup(x => x.GetCollection<BsonDocument>(
                    "devices_summary",
                    It.IsAny<MongoCollectionSettings>()))
                .Returns(collectionMock.Object);

            var service = new OperatingHoursService(databaseMock.Object);

            // Act
            double result = await service.UpdateAsync(
                "motor_01",
                DateTime.UtcNow,
                CancellationToken.None);

            // Assert
            Assert.AreEqual(0, result);

            collectionMock.Verify(
                x => x.UpdateOneAsync(
                    It.IsAny<FilterDefinition<BsonDocument>>(),
                    It.IsAny<UpdateDefinition<BsonDocument>>(),
                    It.IsAny<UpdateOptions>(),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }
}