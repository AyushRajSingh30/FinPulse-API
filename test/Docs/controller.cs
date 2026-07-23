using EnterpriseCore.Controllers;
using EnterpriseCore.Exceptions;
using EnterpriseCore.Logging;
using EnterpriseCore.Model;
using EnterpriseCore.Model.ResponseDto;
using EnterpriseCore.Services.Interface;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = EnterpriseCore.Logging.ILoggerProvider;

namespace test.Controller
{
    public class AzureControllerTests
    {
        private readonly Mock<IAzureService> _mockAzureService;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly AzureController _controller;

        public AzureControllerTests()
        {
            // new Mock<T> - created mock instance of object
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
        
        // MethodName_Conditions_ExpectedResult - Function name rule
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

            // Setup rule to define: "When this method is called with these arguments..."
            // It.IsAny<T>() does not care what value is passed, as long as it is of type T
			_mockAzureService
				.Setup(s => s.UploadBlobAsync(It.IsAny<LoggingProperties>(), mockFile.Object, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.UploadBlob(uploadDto, CancellationToken.None);

            // Assert
            // Check what the controller returns
            var okResult = Assert.IsType<OkObjectResult>(result);
            // Check what value it contains
            var value = okResult.Value;
            // value is not null
            Assert.NotNull(value);

            // Extracted value properties
            var statusCodeProp = value.GetType().GetProperty("StatusCode");
            var responseProp = value.GetType().GetProperty("response");

            Assert.NotNull(statusCodeProp);
            Assert.NotNull(responseProp);

            var statusCode = (int)(statusCodeProp.GetValue(value) ?? 0);
            var response = (ResponseDto)(responseProp.GetValue(value) ?? new ResponseDto());

            // Expected result match
            Assert.Equal(0, statusCode);
            Assert.Equal(0, response.StatusCode);
            Assert.False(response.IsError);
        }

       
    }
}
