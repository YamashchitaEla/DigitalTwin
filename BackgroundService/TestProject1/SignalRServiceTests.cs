using BackgroundService.Services;
using Microsoft.AspNetCore.SignalR;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Threading;
using System.Threading.Tasks;

namespace TestsMS
{
    [TestClass]
    public class SignalRServiceTests
    {
        [TestMethod]
        public async Task SendTelemetry_CallsSendAsync()
        {
            // Arrange
            var clientProxyMock = new Mock<IClientProxy>();

            // Очукуємо виклик ReceiveTelemetry
            clientProxyMock
                .Setup(x => x.SendCoreAsync(
                    "ReceiveTelemetry",
                    It.IsAny<object[]>(),
                    It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask); // успішне завершення при виклику
            var clientsMock = new Mock<IHubClients>();
            // Клієнтами будуть фейкові
            clientsMock.Setup(x => x.All).Returns(clientProxyMock.Object);

            var hubContextMock = new Mock<IHubContext<TelemetryHubSignalR>>();
            hubContextMock.Setup(x => x.Clients).Returns(clientsMock.Object);

            var service = new SignalRService(hubContextMock.Object);
            var payload = new { Value = 123 };

            // Act
            await service.SendTelemetry(payload, CancellationToken.None);

            // Assert
            // Чи був виклик?
            clientProxyMock.Verify(x =>
                x.SendCoreAsync(
                    "ReceiveTelemetry",
                    It.IsAny<object[]>(),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }
}