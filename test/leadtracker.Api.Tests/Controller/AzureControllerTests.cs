using leadtracker.Api.Controllers;
using leadtracker.Application.DTOs.Common;
using leadtracker.Application.DTOs.RequestDto;
using leadtracker.Application.DTOs.ResponseDto;
using leadtracker.Application.Interfaces.Services;
using leadtracker.Application.Logging;
using leadtracker.Domain.Common;
using leadtracker.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = leadtracker.Application.Interfaces.Services.ILoggerProvider;

namespace leadtracker.Api.Tests.Controller
{
    public class AzureControllerTests
    {
        private readonly Mock<IAzureService> _mockAzureService;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly AzureController _controller;

        public AzureControllerTests()
        {
            _mockAzureService = new Mock<IAzureService>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            // Setup ForContext to return the mock logger itself to prevent NullReferenceExceptions during logging calls.
            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<AzureController>())
                .Returns(_mockLogger.Object);

            _controller = new AzureController(_mockLoggerProvider.Object, _mockAzureService.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
        }

        private Mock<IFormFile> CreateMockFormFile(string fileName, string contentType, long length)
        {
            var mockFile = new Mock<IFormFile>();
            mockFile.Setup(f => f.FileName).Returns(fileName);
            mockFile.Setup(f => f.ContentType).Returns(contentType);
            mockFile.Setup(f => f.Length).Returns(length);
            return mockFile;
        }

        private void SetupHttpContext(string method, string path)
        {
            _controller.HttpContext.Request.Method = method;
            _controller.HttpContext.Request.Path = path;
        }

        [Fact]
        public async Task UploadBlob_ValidFile_ReturnsOkWithSuccessStatus()
        {
            // Arrange
            SetupHttpContext("POST", "/api/Azure/upload/blob");
            var mockFile = CreateMockFormFile("test.txt", "text/plain", 100);

            var uploadDto = new UploadBlobDto
            {
                File = mockFile.Object
            };

            _mockAzureService
                .Setup(s => s.UploadBlobAsync(It.IsAny<LoggingProperties>(), mockFile.Object, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.UploadBlob(uploadDto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var isErrorProp = value.GetType().GetProperty("isError");

            Assert.NotNull(messageProp);
            Assert.NotNull(isErrorProp);

            var message = (string?)messageProp.GetValue(value);
            var isError = (bool?)isErrorProp.GetValue(value);

            Assert.Equal(string.Format(AppMessage.BlobUploadSuccessFormat, "test.txt"), message);
            Assert.False(isError);
        }

        [Fact]
        public async Task UploadBlob_ExceptionThrown_ReturnsInternalServerError()
        {
            // Arrange
            SetupHttpContext("POST", "/api/Azure/upload/blob");
            var mockFile = CreateMockFormFile("test.txt", "text/plain", 100);

            var uploadDto = new UploadBlobDto
            {
                File = mockFile.Object
            };

            _mockAzureService
                .Setup(s => s.UploadBlobAsync(It.IsAny<LoggingProperties>(), mockFile.Object, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Upload failed"));

            // Act
            var result = await _controller.UploadBlob(uploadDto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var isErrorProp = value.GetType().GetProperty("isError");

            Assert.NotNull(messageProp);
            Assert.NotNull(isErrorProp);

            var isError = (bool?)isErrorProp.GetValue(value);
            Assert.True(isError);
        }

        [Fact]
        public async Task DeleteBlob_BlobExists_ReturnsOkSuccess()
        {
            // Arrange
            string blobName = "test-blob.png";
            SetupHttpContext("DELETE", $"/api/Azure/delete/{blobName}");

            _mockAzureService
                .Setup(s => s.DeleteBlobAsync(It.IsAny<LoggingProperties>(), blobName, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act
            var result = await _controller.DeleteBlob(blobName, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var isErrorProp = value.GetType().GetProperty("isError");

            Assert.NotNull(messageProp);
            Assert.NotNull(isErrorProp);

            var message = (string?)messageProp.GetValue(value);
            var isError = (bool?)isErrorProp.GetValue(value);

            Assert.False(isError);
            Assert.Equal(string.Format(AppMessage.BlobDeleteSuccessFormat, blobName), message);
        }

        [Fact]
        public async Task DeleteBlob_BlobDoesNotExist_ReturnsNotFoundError()
        {
            // Arrange
            string blobName = "non-existent.png";
            SetupHttpContext("DELETE", $"/api/Azure/delete/{blobName}");

            _mockAzureService
                .Setup(s => s.DeleteBlobAsync(It.IsAny<LoggingProperties>(), blobName, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            // Act
            var result = await _controller.DeleteBlob(blobName, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.NotFound, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var isErrorProp = value.GetType().GetProperty("isError");

            Assert.NotNull(messageProp);
            Assert.NotNull(isErrorProp);

            var message = (string?)messageProp.GetValue(value);
            var isError = (bool?)isErrorProp.GetValue(value);

            Assert.True(isError);
            Assert.Equal(string.Format(AppMessage.BlobNotFoundFormat, blobName), message);
        }

        [Fact]
        public async Task DeleteBlob_ExceptionThrown_ReturnsInternalServerError()
        {
            // Arrange
            string blobName = "error-blob.png";
            SetupHttpContext("DELETE", $"/api/Azure/delete/{blobName}");

            _mockAzureService
                .Setup(s => s.DeleteBlobAsync(It.IsAny<LoggingProperties>(), blobName, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database deletion failure"));

            // Act
            var result = await _controller.DeleteBlob(blobName, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var isErrorProp = value.GetType().GetProperty("isError");

            Assert.NotNull(messageProp);
            Assert.NotNull(isErrorProp);

            var isError = (bool?)isErrorProp.GetValue(value);
            Assert.True(isError);
        }

    }
}
