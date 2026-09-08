using AutoMapper;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Exceptions;
using Moq;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

namespace taskmanager.Application.Tests.Services
{
    public class LabelServiceTests
    {
        private readonly Mock<ILabelRepository> _mockLabelRepository;
        private readonly Mock<ITaskService> _mockTaskService;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly LabelService _service;
        private readonly LoggingProperties _loggingProperties;

        public LabelServiceTests()
        {
            _mockLabelRepository = new Mock<ILabelRepository>();
            _mockTaskService = new Mock<ITaskService>();
            _mockMapper = new Mock<IMapper>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            _mockLoggerProvider.Setup(l => l.GetLogger<LabelService>()).Returns(_mockLogger.Object);
            _mockLogger.Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>())).Returns(_mockLogger.Object);

            _service = new LabelService(_mockLabelRepository.Object, _mockTaskService.Object, _mockMapper.Object, _mockLoggerProvider.Object);
            _loggingProperties = new LoggingProperties { UserID = "user123", CompanyId = "company123" };
        }

        [Fact]
        public async Task CreateLabelAsync_ValidDto_ReturnsCreatedLabel()
        {
            var dto = new CreateLabelDto { Name = "Work", Color = "#ff0000" };
            var labelItem = new LabelItem { Id = "66b123456789012345678901", Name = "Work", Color = "#ff0000" };
            var expectedResponse = new LabelResponseDto { Id = "66b123456789012345678901", Name = "Work", Color = "#ff0000" };

            _mockLabelRepository.Setup(r => r.GetByNameAsync(_loggingProperties, "Work", It.IsAny<CancellationToken>()))
                .ReturnsAsync((LabelItem?)null);
            _mockMapper.Setup(m => m.Map<LabelItem>(dto)).Returns(labelItem);
            _mockLabelRepository.Setup(r => r.CreateAsync(_loggingProperties, It.IsAny<LabelItem>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(labelItem);
            _mockMapper.Setup(m => m.Map<LabelResponseDto>(labelItem)).Returns(expectedResponse);

            var result = await _service.CreateLabelAsync(_loggingProperties, dto);

            Assert.NotNull(result);
            Assert.Equal("Work", result.Name);
            Assert.Equal("#ff0000", result.Color);
        }

        [Fact]
        public async Task CreateLabelAsync_EmptyName_ThrowsAppException()
        {
            var dto = new CreateLabelDto { Name = "   " };

            await Assert.ThrowsAsync<AppException>(() => _service.CreateLabelAsync(_loggingProperties, dto));
        }

        [Fact]
        public async Task CreateLabelAsync_DuplicateName_ThrowsAppException()
        {
            var dto = new CreateLabelDto { Name = "Work" };
            var existingLabel = new LabelItem { Id = "66b123456789012345678901", Name = "Work" };

            _mockLabelRepository.Setup(r => r.GetByNameAsync(_loggingProperties, "Work", It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingLabel);

            await Assert.ThrowsAsync<AppException>(() => _service.CreateLabelAsync(_loggingProperties, dto));
        }

        [Fact]
        public async Task GetLabelByIdAsync_ExistingId_ReturnsLabel()
        {
            var labelItem = new LabelItem { Id = "label123", Name = "Personal" };
            var expectedResponse = new LabelResponseDto { Id = "label123", Name = "Personal" };

            _mockLabelRepository.Setup(r => r.GetByIdAsync(_loggingProperties, "label123", It.IsAny<CancellationToken>()))
                .ReturnsAsync(labelItem);
            _mockMapper.Setup(m => m.Map<LabelResponseDto>(labelItem)).Returns(expectedResponse);

            var result = await _service.GetLabelByIdAsync(_loggingProperties, "label123");

            Assert.NotNull(result);
            Assert.Equal("label123", result.Id);
            Assert.Equal("Personal", result.Name);
        }

        [Fact]
        public async Task GetLabelByIdAsync_NotFound_ThrowsAppException()
        {
            _mockLabelRepository.Setup(r => r.GetByIdAsync(_loggingProperties, "nonexistent", It.IsAny<CancellationToken>()))
                .ReturnsAsync((LabelItem?)null);

            await Assert.ThrowsAsync<AppException>(() => _service.GetLabelByIdAsync(_loggingProperties, "nonexistent"));
        }

        [Fact]
        public async Task GetLabelsAsync_ReturnsLabelList()
        {
            var filter = new LabelFilterDto();
            var expectedResponse = new List<LabelResponseDto>
            {
                new LabelResponseDto { Id = "l1", Name = "A", TotalTasks = 5, ActiveTasks = 3, CompletedTasks = 2 },
                new LabelResponseDto { Id = "l2", Name = "B", TotalTasks = 0, ActiveTasks = 0, CompletedTasks = 0 }
            };

            _mockLabelRepository.Setup(r => r.GetLabelsAsync(_loggingProperties, filter, It.IsAny<CancellationToken>()))
                .ReturnsAsync((expectedResponse, 2L));

            var result = await _service.GetLabelsAsync(_loggingProperties, filter);

            Assert.NotNull(result);
            Assert.Equal(2L, result.TotalCount);
            var items = Assert.IsAssignableFrom<List<LabelResponseDto>>(result.Items);
            Assert.Equal(2, items.Count);
            Assert.Equal(5, items[0].TotalTasks);
            Assert.Equal(3, items[0].ActiveTasks);
            Assert.Equal(2, items[0].CompletedTasks);
        }

        [Fact]
        public async Task UpdateLabelAsync_ValidUpdate_ReturnsUpdatedLabel()
        {
            var dto = new UpdateLabelDto { Name = "Urgent", Color = "#ff00ff" };
            var existingLabel = new LabelItem { Id = "l1", Name = "High", Color = "#000000" };
            var updatedLabel = new LabelItem { Id = "l1", Name = "Urgent", Color = "#ff00ff" };
            var expectedResponse = new LabelResponseDto { Id = "l1", Name = "Urgent", Color = "#ff00ff" };

            _mockLabelRepository.Setup(r => r.GetByIdAsync(_loggingProperties, "l1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingLabel);
            _mockLabelRepository.Setup(r => r.GetByNameAsync(_loggingProperties, "Urgent", It.IsAny<CancellationToken>()))
                .ReturnsAsync((LabelItem?)null);
            _mockLabelRepository.Setup(r => r.UpdateAsync(_loggingProperties, existingLabel, It.IsAny<CancellationToken>()))
                .ReturnsAsync(updatedLabel);
            _mockMapper.Setup(m => m.Map<LabelResponseDto>(updatedLabel)).Returns(expectedResponse);

            var result = await _service.UpdateLabelAsync(_loggingProperties, "l1", dto);

            Assert.NotNull(result);
            Assert.Equal("Urgent", result.Name);
        }

        [Fact]
        public async Task DeleteLabelAsync_ExistingId_DeletesSuccessfully()
        {
            var existingLabel = new LabelItem { Id = "l1", Name = "Work" };

            _mockLabelRepository.Setup(r => r.GetByIdAsync(_loggingProperties, "l1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingLabel);
            _mockLabelRepository.Setup(r => r.DeleteAsync(_loggingProperties, "l1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            await _service.DeleteLabelAsync(_loggingProperties, "l1");

            _mockLabelRepository.Verify(r => r.DeleteAsync(_loggingProperties, "l1", It.IsAny<CancellationToken>()), Times.Once);
            _mockTaskService.Verify(s => s.RemoveLabelFromTasksAsync(_loggingProperties, "l1", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task TogglePinAsync_ExistingId_TogglesPinSuccessfully()
        {
            var existingLabel = new LabelItem { Id = "l1", Name = "Work", IsPinned = false };
            var updatedLabel = new LabelItem { Id = "l1", Name = "Work", IsPinned = true };
            var expectedResponse = new LabelResponseDto { Id = "l1", Name = "Work", IsPinned = true };

            _mockLabelRepository.Setup(r => r.GetByIdAsync(_loggingProperties, "l1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingLabel);
            _mockLabelRepository.Setup(r => r.UpdateAsync(_loggingProperties, existingLabel, It.IsAny<CancellationToken>()))
                .ReturnsAsync(updatedLabel);
            _mockMapper.Setup(m => m.Map<LabelResponseDto>(updatedLabel)).Returns(expectedResponse);

            var result = await _service.TogglePinAsync(_loggingProperties, "l1");

            Assert.NotNull(result);
            Assert.True(result.IsPinned);
            Assert.True(existingLabel.IsPinned);
        }
    }
}
