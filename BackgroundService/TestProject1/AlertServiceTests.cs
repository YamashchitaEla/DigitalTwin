using BackgroundService.Interfaces;
using BackgroundService.Models;
using BackgroundService.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MongoDB.Bson;
using MongoDB.Driver;
using Moq;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;

namespace TestsMS
{
    [TestClass]
    public sealed class AlertServiceTests
    {
        // Заглушки та імітації
        private Mock<IMongoDatabase> _mockDatabase;
        private Mock<IMongoCollection<DeviceAlert>> _mockCollection;
        private Mock<ISignalRService> _mockSignalRService;
        private AlertService _alertService;

        [TestInitialize]
        public void Setup()
        {
            _mockDatabase = new Mock<IMongoDatabase>();
            _mockCollection = new Mock<IMongoCollection<DeviceAlert>>();
            _mockSignalRService = new Mock<ISignalRService>();

            // Налаштовуємо повернення мока колекції при зверненні до бази даних
            _mockDatabase.Setup(db => db.GetCollection<DeviceAlert>("alerts", null)).Returns(_mockCollection.Object);

            _alertService = new AlertService(_mockDatabase.Object, _mockSignalRService.Object);
        }

        // Допоміжний метод для симуляції роботи курсора MongoDB (для роботи ToListAsync). Повертається мок курсора з типом T всередині
        private Mock<IAsyncCursor<T>> SetupCursor<T>(List<T> items)
        {
            var mockCursor = new Mock<IAsyncCursor<T>>();

            // Імітуємо поведінку: спочатку є дані (true), потім вони закінчуються (false)
            mockCursor.SetupSequence(c => c.MoveNextAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(true)
                .ReturnsAsync(false);

            mockCursor.Setup(c => c.Current).Returns(items);
            return mockCursor;
        }

        [TestMethod]
        public async Task ProcessAlerts_MotorOverheating_NoActiveAlert_CreatesNewAlert()
        {
            // Arrange
            var deviceId = "motor_01";
            var now = DateTime.UtcNow;

            // Початковий стан: у базі немає активних алертів (кеш порожній)
            var mockCursor = SetupCursor(new List<DeviceAlert>());
            // Якщо викликано FindAsync з будь-яким фільтром та параметрами повернути курсор
            _mockCollection.Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<DeviceAlert>>(),
                    It.IsAny<FindOptions<DeviceAlert, DeviceAlert>>(),
                    It.IsAny<CancellationToken>())).ReturnsAsync(mockCursor.Object);

            // Формуємо тестові вхідні дані (температура 90°C > критичних 85°C)
            var aggregatedDocs = new List<BsonDocument>
            {
                new BsonDocument
                {
                    { "latest", new BsonDocument
                        {
                            { "deviceId", deviceId },
                            { "deviceType", "motor" },
                            { "rollingMetrics", new BsonDocument { { "rollingAvgTemp", 90.0 } } }
                        }
                    }
                }
            };

            // Act
            await _alertService.ProcessAlerts(aggregatedDocs, now, CancellationToken.None);

            // Assert
            // Перевіряємо, що новий алерт було успішно записано в базу даних MongoDB, чи був викликаний метод 1 раз з правильним алертом
            _mockCollection.Verify(c => c.InsertOneAsync(
                It.Is<DeviceAlert>(a => a.DeviceId == deviceId && a.IsActive && a.Severity == "Critical"),
                null, // -options
                It.IsAny<CancellationToken>()),
                Times.Once);

            // Перевіряємо, що SignalR надіслав сповіщення про новий алерт
            _mockSignalRService.Verify(s => s.SendAlert(
                It.Is<DeviceAlert>(a => a.DeviceId == deviceId && a.IsActive),
                It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [TestMethod]
        public async Task ProcessAlerts_MotorNormalTemperature_ActiveAlertExists_ClosesAlert()
        {
            // Arrange
            var deviceId = "motor_01";
            var now = DateTime.UtcNow;

            // Початковий стан: у базі вже є активний алерт для цього двигуна
            var existingAlert = new DeviceAlert { DeviceId = deviceId, IsActive = true, Severity = "Critical" };
            // Створюємо курсор що вже повернув алерт
            var mockCursor = SetupCursor(new List<DeviceAlert> { existingAlert });

            _mockCollection
                .Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<DeviceAlert>>(),
                    It.IsAny<FindOptions<DeviceAlert, DeviceAlert>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockCursor.Object);

            // Очкуваний результат
            var closedAlert = new DeviceAlert { DeviceId = deviceId, IsActive = false, Severity = "Critical" };
            // При виклику FindOneAndUpdateAsync повернути closedAlert
            _mockCollection
                .Setup(c => c.FindOneAndUpdateAsync(
                    It.IsAny<FilterDefinition<DeviceAlert>>(),
                    It.IsAny<UpdateDefinition<DeviceAlert>>(),
                    It.IsAny<FindOneAndUpdateOptions<DeviceAlert, DeviceAlert>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(closedAlert);

            // Тестові дані: температура нормалізувалася (70°C <= 85°C)
            var aggregatedDocs = new List<BsonDocument>
            {
                new BsonDocument
                {
                    { "latest", new BsonDocument
                        {
                            { "deviceId", deviceId },
                            { "deviceType", "motor" },
                            { "rollingMetrics", new BsonDocument { { "rollingAvgTemp", 70.0 } } }
                        }
                    }
                }
            };

            // Act
            await _alertService.ProcessAlerts(aggregatedDocs, now, CancellationToken.None);

            // Assert
            // Чи викликаний був метод 
            _mockCollection.Verify(c => c.FindOneAndUpdateAsync(
                It.IsAny<FilterDefinition<DeviceAlert>>(),
                It.IsAny<UpdateDefinition<DeviceAlert>>(),
                It.IsAny<FindOneAndUpdateOptions<DeviceAlert, DeviceAlert>>(),
                It.IsAny<CancellationToken>()),
                Times.Once);

            // Перевіряємо виклики SignalR (має бути рівно 2 рази):
            // 1-й — коли завантажився початковий кеш активних алертів у LoadActiveAlertsAsync
            // 2-й — коли алерт було успішно закрито у CloseAlertIfExists
            _mockSignalRService.Verify(s => s.SendAlert(
                It.Is<DeviceAlert>(a => a.DeviceId == deviceId),
                It.IsAny<CancellationToken>()),
                Times.Exactly(2));
        }
    }
}