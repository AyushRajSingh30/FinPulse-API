using taskmanager.Api.Controllers;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Net;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

namespace taskmanager.Api.Tests.Controller
{
    public class LabelControllerTests
    {
        private readonly Mock<ILabelService> _mockLabelService;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly LabelController _controller;

        public LabelControllerTests()
        {
            _mockLabelService = new Mock<ILabelService>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<LabelController>())
                .Returns(_mockLogger.Object);

            _controller = new LabelController(_mockLoggerProvider.Object, _mockLabelService.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
        }

        private void SetupHttpContext(string method, string path)
        {
            _controller.HttpContext.Request.Method = method;
            _controller.HttpContext.Request.Path = path;
        }

        [Fact]
        public async Task CreateLabel_Success_ReturnsCreated()
        {
            SetupHttpContext("POST", "/api/v1/label");
            var dto = new CreateLabelDto { Name = "Work", Color = "#ff0000" };
            var responseDto = new LabelResponseDto { Id = "66b123456789012345678901", Name = "Work", Color = "#ff0000" };

            _mockLabelService.Setup(s => s.CreateLabelAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(responseDto);

            var result = await _controller.CreateLabel(dto, CancellationToken.None) as ObjectResult;

            Assert.NotNull(result);
            Assert.Equal((int)HttpStatusCode.Created, result.StatusCode);
        }

        [Fact]
        public async Task GetLabelById_Success_ReturnsOk()
        {
            SetupHttpContext("GET", "/api/v1/label/66b123456789012345678901");
            var responseDto = new LabelResponseDto { Id = "66b123456789012345678901", Name = "Work" };

            _mockLabelService.Setup(s => s.GetLabelByIdAsync(It.IsAny<LoggingProperties>(), "66b123456789012345678901", It.IsAny<CancellationToken>()))
                .ReturnsAsync(responseDto);

            var result = await _controller.GetLabelById("66b123456789012345678901", CancellationToken.None) as ObjectResult;

            Assert.NotNull(result);
            Assert.Equal((int)HttpStatusCode.OK, result.StatusCode);
        }

        [Fact]
        public async Task GetLabels_Success_ReturnsOk()
        {
            SetupHttpContext("GET", "/api/v1/label");
            var filter = new LabelFilterDto();
            var responseList = new List<LabelResponseDto> { new LabelResponseDto { Id = "l1", Name = "A" } };
            var listResponse = new ListResponseDto
            {
                Items = responseList,
                TotalCount = 1,
                TotalPages = 1
            };

            _mockLabelService.Setup(s => s.GetLabelsAsync(It.IsAny<LoggingProperties>(), filter, It.IsAny<CancellationToken>()))
                .ReturnsAsync(listResponse);

            var result = await _controller.GetLabels(filter, CancellationToken.None) as ObjectResult;

            Assert.NotNull(result);
            Assert.Equal((int)HttpStatusCode.OK, result.StatusCode);
        }

        [Fact]
        public async Task UpdateLabel_Success_ReturnsOk()
        {
            SetupHttpContext("PUT", "/api/v1/label/66b123456789012345678901");
            var dto = new UpdateLabelDto { Name = "Updated" };
            var responseDto = new LabelResponseDto { Id = "66b123456789012345678901", Name = "Updated" };

            _mockLabelService.Setup(s => s.UpdateLabelAsync(It.IsAny<LoggingProperties>(), "66b123456789012345678901", dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(responseDto);

            var result = await _controller.UpdateLabel("66b123456789012345678901", dto, CancellationToken.None) as ObjectResult;

            Assert.NotNull(result);
            Assert.Equal((int)HttpStatusCode.OK, result.StatusCode);
        }

        [Fact]
        public async Task DeleteLabel_Success_ReturnsOk()
        {
            SetupHttpContext("DELETE", "/api/v1/label/66b123456789012345678901");

            _mockLabelService.Setup(s => s.DeleteLabelAsync(It.IsAny<LoggingProperties>(), "66b123456789012345678901", It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var result = await _controller.DeleteLabel("66b123456789012345678901", CancellationToken.None) as ObjectResult;

            Assert.NotNull(result);
            Assert.Equal((int)HttpStatusCode.OK, result.StatusCode);
        }

        [Fact]
        public async Task TogglePin_Success_ReturnsOk()
        {
            SetupHttpContext("PATCH", "/api/v1/label/66b123456789012345678901/pin");
            var responseDto = new LabelResponseDto { Id = "66b123456789012345678901", Name = "Work", IsPinned = true };

            _mockLabelService.Setup(s => s.TogglePinAsync(It.IsAny<LoggingProperties>(), "66b123456789012345678901", It.IsAny<CancellationToken>()))
                .ReturnsAsync(responseDto);

            var result = await _controller.TogglePin("66b123456789012345678901", CancellationToken.None) as ObjectResult;

            Assert.NotNull(result);
            Assert.Equal((int)HttpStatusCode.OK, result.StatusCode);
        }
    }
}
