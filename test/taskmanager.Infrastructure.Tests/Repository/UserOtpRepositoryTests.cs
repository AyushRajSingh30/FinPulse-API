using taskmanager.Application.DTOs.Common;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using taskmanager.Infrastructure.Repositories;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

namespace taskmanager.Infrastructure.Tests.Repository
{
    public class UserOtpRepositoryTests
    {
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly Mock<IMongoClient> _mockMongoClient;
        private readonly Mock<IMongoDatabase> _mockMongoDatabase;
        private readonly Mock<IMongoCollection<UserOtp>> _mockCollection;
        private readonly UserOtpRepository _repository;

        public UserOtpRepositoryTests()
        {
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();
            _mockConfiguration = new Mock<IConfiguration>();
            _mockMongoClient = new Mock<IMongoClient>();
            _mockMongoDatabase = new Mock<IMongoDatabase>();
            _mockCollection = new Mock<IMongoCollection<UserOtp>>();

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<UserOtpRepository>())
                .Returns(_mockLogger.Object);

            _mockConfiguration
                .Setup(c => c[Constants.MongoDb.DatabaseName])
                .Returns("TestDb");

            _mockMongoClient
                .Setup(c => c.GetDatabase("TestDb", null))
                .Returns(_mockMongoDatabase.Object);

            _mockMongoDatabase
                .Setup(db => db.GetCollection<UserOtp>(Constants.Collection.UserOtps, null))
                .Returns(_mockCollection.Object);

            _repository = new UserOtpRepository(_mockLoggerProvider.Object, _mockConfiguration.Object, _mockMongoClient.Object);
        }

        [Fact]
        public async Task CreateAsync_Successful_CallsInsertOne()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var otp = new UserOtp { Id = "o1", UserId = "u1", OtpCode = "123456" };

            _mockCollection
                .Setup(c => c.InsertOneAsync(otp, It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _repository.CreateAsync(loggingProperties, otp, CancellationToken.None);

            // Assert
            _mockCollection.Verify(c => c.InsertOneAsync(otp, It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_ExceptionThrown_LogsAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var otp = new UserOtp { Id = "o1" };

            _mockCollection
                .Setup(c => c.InsertOneAsync(otp, It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Insert failure"));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() =>
                _repository.CreateAsync(loggingProperties, otp, CancellationToken.None));
        }

        [Fact]
        public async Task UpdateAsync_Successful_CallsReplaceOne()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var otp = new UserOtp { Id = "o1", UserId = "u1" };
            var mockResult = new Mock<ReplaceOneResult>();

            _mockCollection
                .Setup(c => c.ReplaceOneAsync(
                    It.IsAny<FilterDefinition<UserOtp>>(),
                    otp,
                    It.IsAny<ReplaceOptions>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResult.Object);

            // Act
            await _repository.UpdateAsync(loggingProperties, otp, CancellationToken.None);

            // Assert
            _mockCollection.Verify(c => c.ReplaceOneAsync(
                It.IsAny<FilterDefinition<UserOtp>>(),
                otp,
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_ExceptionThrown_LogsAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var otp = new UserOtp { Id = "o1" };

            _mockCollection
                .Setup(c => c.ReplaceOneAsync(
                    It.IsAny<FilterDefinition<UserOtp>>(),
                    otp,
                    It.IsAny<ReplaceOptions>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Replace failure"));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() =>
                _repository.UpdateAsync(loggingProperties, otp, CancellationToken.None));
        }

        [Fact]
        public async Task GetActiveOtpByUserIdAsync_OtpExists_ReturnsOtp()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var userId = "u1";
            var otp = new UserOtp { Id = "o1", UserId = userId, OtpCode = "123456" };
            var mockCursor = SetupMockCursor(new List<UserOtp> { otp });

            _mockCollection
                .Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<UserOtp>>(),
                    It.IsAny<FindOptions<UserOtp, UserOtp>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockCursor.Object);

            // Act
            var result = await _repository.GetActiveOtpByUserIdAsync(loggingProperties, userId, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("123456", result!.OtpCode);
        }

        [Fact]
        public async Task GetActiveOtpByUserIdAsync_ExceptionThrown_LogsAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            _mockCollection
                .Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<UserOtp>>(),
                    It.IsAny<FindOptions<UserOtp, UserOtp>>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Query error"));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() =>
                _repository.GetActiveOtpByUserIdAsync(loggingProperties, "u1", CancellationToken.None));
        }

        [Fact]
        public async Task DeleteByUserIdAsync_Successful_CallsDeleteMany()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var userId = "u1";
            var mockDeleteResult = new DeleteResult.Acknowledged(2);

            _mockCollection
                .Setup(c => c.DeleteManyAsync(
                    It.IsAny<FilterDefinition<UserOtp>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockDeleteResult);

            // Act
            await _repository.DeleteByUserIdAsync(loggingProperties, userId, CancellationToken.None);

            // Assert
            _mockCollection.Verify(c => c.DeleteManyAsync(
                It.IsAny<FilterDefinition<UserOtp>>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteByUserIdAsync_ExceptionThrown_LogsAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();

            _mockCollection
                .Setup(c => c.DeleteManyAsync(
                    It.IsAny<FilterDefinition<UserOtp>>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Delete many error"));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() =>
                _repository.DeleteByUserIdAsync(loggingProperties, "u1", CancellationToken.None));
        }

        [Fact]
        public async Task DeleteAsync_Successful_CallsDeleteOne()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var id = "o1";
            var mockDeleteResult = new DeleteResult.Acknowledged(1);

            _mockCollection
                .Setup(c => c.DeleteOneAsync(
                    It.IsAny<FilterDefinition<UserOtp>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockDeleteResult);

            // Act
            await _repository.DeleteAsync(loggingProperties, id, CancellationToken.None);

            // Assert
            _mockCollection.Verify(c => c.DeleteOneAsync(
                It.IsAny<FilterDefinition<UserOtp>>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteAsync_ExceptionThrown_LogsAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();

            _mockCollection
                .Setup(c => c.DeleteOneAsync(
                    It.IsAny<FilterDefinition<UserOtp>>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Delete error"));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() =>
                _repository.DeleteAsync(loggingProperties, "o1", CancellationToken.None));
        }

        private Mock<IAsyncCursor<UserOtp>> SetupMockCursor(List<UserOtp> list)
        {
            var mockCursor = new Mock<IAsyncCursor<UserOtp>>();
            mockCursor.SetupSequence(_ => _.MoveNext(It.IsAny<CancellationToken>()))
                .Returns(true)
                .Returns(false);
            mockCursor.SetupSequence(_ => _.MoveNextAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(true)
                .ReturnsAsync(false);
            mockCursor.Setup(_ => _.Current)
                .Returns(list);
            return mockCursor;
        }
    }
}
