using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using leadtracker.Application.DTOs.Common;
using leadtracker.Application.Interfaces.Services;
using leadtracker.Application.Logging;
using leadtracker.Domain.Common;
using leadtracker.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = leadtracker.Application.Interfaces.Services.ILoggerProvider;

namespace leadtracker.Infrastructure.Tests.Services
{
    public class AzureServiceTests
    {
        private readonly Mock<BlobServiceClient> _mockBlobServiceClient;
        private readonly Mock<BlobContainerClient> _mockContainerClient;
        private readonly Mock<BlobClient> _mockBlobClient;
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly Mock<IHostEnvironment> _mockEnvironment;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;

        private const string ContainerName = "test-container";

        public AzureServiceTests()
        {
            _mockBlobServiceClient = new Mock<BlobServiceClient>();
            _mockContainerClient = new Mock<BlobContainerClient>();
            _mockBlobClient = new Mock<BlobClient>();
            _mockConfiguration = new Mock<IConfiguration>();
            _mockEnvironment = new Mock<IHostEnvironment>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            // Setup hierarchy of Azure Storage clients
            _mockBlobServiceClient
                .Setup(s => s.GetBlobContainerClient(ContainerName))
                .Returns(_mockContainerClient.Object);

            _mockContainerClient
                .Setup(c => c.GetBlobClient(It.IsAny<string>()))
                .Returns(_mockBlobClient.Object);

            // Mock configurations
            _mockConfiguration
                .Setup(c => c[Constants.Azure.StorageContainerName])
                .Returns(ContainerName);

            // Mock logger Provider & logger context enrichment
            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<AzureService>())
                .Returns(_mockLogger.Object);
        }

        private AzureService CreateService()
        {
            return new AzureService(
                _mockBlobServiceClient.Object,
                _mockConfiguration.Object,
                _mockEnvironment.Object,
                _mockLoggerProvider.Object
            );
        }

        private Mock<IFormFile> CreateMockFormFile(string fileName, string contentType, string content)
        {
            var mockFile = new Mock<IFormFile>();
            var bytes = Encoding.UTF8.GetBytes(content);
            var stream = new MemoryStream(bytes);

            mockFile.Setup(f => f.FileName).Returns(fileName);
            mockFile.Setup(f => f.ContentType).Returns(contentType);
            mockFile.Setup(f => f.Length).Returns(bytes.Length);
            mockFile.Setup(f => f.OpenReadStream()).Returns(stream);

            return mockFile;
        }

        [Fact]
        public async Task UploadBlobAsync_Development_CreatesContainerAndUploadsFile()
        {
            // Arrange
            _mockEnvironment.Setup(e => e.EnvironmentName).Returns(Environments.Development);
            var service = CreateService();
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/Azure" };
            var mockFile = CreateMockFormFile("test.txt", "text/plain", "hello world");

            _mockContainerClient
                .Setup(c => c.CreateIfNotExistsAsync(It.IsAny<PublicAccessType>(), It.IsAny<System.Collections.Generic.IDictionary<string, string>>(), It.IsAny<BlobContainerEncryptionScopeOptions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Mock.Of<Response<BlobContainerInfo>>());

            _mockBlobClient
                .Setup(b => b.UploadAsync(It.IsAny<Stream>(), It.IsAny<BlobUploadOptions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Mock.Of<Response<BlobContentInfo>>());

            // Act
            await service.UploadBlobAsync(loggingProperties, mockFile.Object, CancellationToken.None);

            // Assert
            _mockContainerClient.Verify(
                c => c.CreateIfNotExistsAsync(PublicAccessType.None, null, null, It.IsAny<CancellationToken>()),
                Times.Once
            );

            _mockBlobClient.Verify(
                b => b.UploadAsync(It.IsAny<Stream>(), It.Is<BlobUploadOptions>(o => o.HttpHeaders.ContentType == "text/plain"), It.IsAny<CancellationToken>()),
                Times.Once
            );
        }

        [Fact]
        public async Task UploadBlobAsync_Production_DoesNotCreateContainerAndUploadsFile()
        {
            // Arrange
            _mockEnvironment.Setup(e => e.EnvironmentName).Returns(Environments.Production);
            var service = CreateService();
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/Azure" };
            var mockFile = CreateMockFormFile("test.txt", "text/plain", "hello world");

            _mockBlobClient
                .Setup(b => b.UploadAsync(It.IsAny<Stream>(), It.IsAny<BlobUploadOptions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Mock.Of<Response<BlobContentInfo>>());

            // Act
            await service.UploadBlobAsync(loggingProperties, mockFile.Object, CancellationToken.None);

            // Assert
            _mockContainerClient.Verify(
                c => c.CreateIfNotExistsAsync(It.IsAny<PublicAccessType>(), null, null, It.IsAny<CancellationToken>()),
                Times.Never
            );

            _mockBlobClient.Verify(
                b => b.UploadAsync(It.IsAny<Stream>(), It.Is<BlobUploadOptions>(o => o.HttpHeaders.ContentType == "text/plain"), It.IsAny<CancellationToken>()),
                Times.Once
            );
        }

        [Fact]
        public async Task UploadBlobAsync_ExceptionThrown_LogsAndRethrows()
        {
            // Arrange
            _mockEnvironment.Setup(e => e.EnvironmentName).Returns(Environments.Development);
            var service = CreateService();
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/Azure" };
            var mockFile = CreateMockFormFile("test.txt", "text/plain", "hello world");

            _mockContainerClient
                .Setup(c => c.CreateIfNotExistsAsync(It.IsAny<PublicAccessType>(), null, null, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Azure error"));

            // Act & Assert
            var ex = await Assert.ThrowsAsync<Exception>(() => service.UploadBlobAsync(loggingProperties, mockFile.Object, CancellationToken.None));
            Assert.Equal("Azure error", ex.Message);

            // Verify error was logged
            _mockLogger.Verify(
                l => l.Error(It.IsAny<string>(), nameof(service.UploadBlobAsync), "Azure error"),
                Times.Once
            );
        }

        [Fact]
        public async Task DeleteBlobAsync_BlobExists_ReturnsTrue()
        {
            // Arrange
            _mockEnvironment.Setup(e => e.EnvironmentName).Returns(Environments.Development);
            var service = CreateService();
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/Azure" };
            string blobName = "to-delete.txt";

            var mockResponse = new Mock<Response<bool>>();
            mockResponse.Setup(r => r.Value).Returns(true);

            _mockBlobClient
                .Setup(b => b.DeleteIfExistsAsync(It.IsAny<DeleteSnapshotsOption>(), It.IsAny<BlobRequestConditions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResponse.Object);

            // Act
            var result = await service.DeleteBlobAsync(loggingProperties, blobName, CancellationToken.None);

            // Assert
            Assert.True(result);
            _mockBlobClient.Verify(
                b => b.DeleteIfExistsAsync(DeleteSnapshotsOption.None, null, It.IsAny<CancellationToken>()),
                Times.Once
            );
        }

        [Fact]
        public async Task DeleteBlobAsync_BlobDoesNotExist_ReturnsFalse()
        {
            // Arrange
            _mockEnvironment.Setup(e => e.EnvironmentName).Returns(Environments.Development);
            var service = CreateService();
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/Azure" };
            string blobName = "missing.txt";

            var mockResponse = new Mock<Response<bool>>();
            mockResponse.Setup(r => r.Value).Returns(false);

            _mockBlobClient
                .Setup(b => b.DeleteIfExistsAsync(It.IsAny<DeleteSnapshotsOption>(), It.IsAny<BlobRequestConditions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResponse.Object);

            // Act
            var result = await service.DeleteBlobAsync(loggingProperties, blobName, CancellationToken.None);

            // Assert
            Assert.False(result);
            _mockBlobClient.Verify(
                b => b.DeleteIfExistsAsync(DeleteSnapshotsOption.None, null, It.IsAny<CancellationToken>()),
                Times.Once
            );
        }

        [Fact]
        public async Task DeleteBlobAsync_ExceptionThrown_LogsAndRethrows()
        {
            // Arrange
            _mockEnvironment.Setup(e => e.EnvironmentName).Returns(Environments.Development);
            var service = CreateService();
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/Azure" };
            string blobName = "error-delete.txt";

            _mockBlobClient
                .Setup(b => b.DeleteIfExistsAsync(It.IsAny<DeleteSnapshotsOption>(), It.IsAny<BlobRequestConditions>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Azure delete error"));

            // Act & Assert
            var ex = await Assert.ThrowsAsync<Exception>(() => service.DeleteBlobAsync(loggingProperties, blobName, CancellationToken.None));
            Assert.Equal("Azure delete error", ex.Message);

            // Verify error was logged
            _mockLogger.Verify(
                l => l.Error(It.IsAny<string>(), nameof(service.DeleteBlobAsync), "Azure delete error"),
                Times.Once
            );
        }

        [Fact]
        public void Constructor_MissingConfiguration_ThrowsArgumentNullException()
        {
            // Arrange
            _mockConfiguration
                .Setup(c => c[Constants.Azure.StorageContainerName])
                .Returns((string?)null);

            // Act & Assert
            var ex = Assert.Throws<ArgumentNullException>(() => CreateService());
            Assert.Contains("AzureStorage:ContainerName is not configured.", ex.Message);
        }
    }
}
