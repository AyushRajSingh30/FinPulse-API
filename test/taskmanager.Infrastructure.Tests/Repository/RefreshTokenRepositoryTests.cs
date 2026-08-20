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
    public class RefreshTokenRepositoryTests
    {
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly Mock<IMongoClient> _mockMongoClient;
        private readonly Mock<IMongoDatabase> _mockMongoDatabase;
        private readonly Mock<IMongoCollection<RefreshToken>> _mockCollection;
        private readonly RefreshTokenRepository _repository;

        public RefreshTokenRepositoryTests()
        {
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();
            _mockConfiguration = new Mock<IConfiguration>();
            _mockMongoClient = new Mock<IMongoClient>();
            _mockMongoDatabase = new Mock<IMongoDatabase>();
            _mockCollection = new Mock<IMongoCollection<RefreshToken>>();

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<RefreshTokenRepository>())
                .Returns(_mockLogger.Object);

            _mockConfiguration
                .Setup(c => c[Constants.MongoDb.DatabaseName])
                .Returns("TestDb");

            _mockMongoClient
                .Setup(c => c.GetDatabase("TestDb", null))
                .Returns(_mockMongoDatabase.Object);

            _mockMongoDatabase
                .Setup(db => db.GetCollection<RefreshToken>(Constants.Collection.RefreshTokens, null))
                .Returns(_mockCollection.Object);

            _repository = new RefreshTokenRepository(_mockLoggerProvider.Object, _mockConfiguration.Object, _mockMongoClient.Object);
        }

        [Fact]
        public async Task CreateAsync_Successful_CallsInsertOne()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var token = new RefreshToken { Id = "t1", Token = "token123" };

            _mockCollection
                .Setup(c => c.InsertOneAsync(token, It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _repository.CreateAsync(loggingProperties, token, CancellationToken.None);

            // Assert
            _mockCollection.Verify(c => c.InsertOneAsync(token, It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_ExceptionThrown_LogsAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var token = new RefreshToken { Id = "t1" };

            _mockCollection
                .Setup(c => c.InsertOneAsync(token, It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Insert failure"));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() =>
                _repository.CreateAsync(loggingProperties, token, CancellationToken.None));
        }

        [Fact]
        public async Task GetByTokenAsync_TokenExists_ReturnsToken()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var tokenString = "token123";
            var token = new RefreshToken { Id = "t1", Token = tokenString };
            var mockCursor = SetupMockCursor(new List<RefreshToken> { token });

            _mockCollection
                .Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<RefreshToken>>(),
                    It.IsAny<FindOptions<RefreshToken, RefreshToken>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockCursor.Object);

            // Act
            var result = await _repository.GetByTokenAsync(loggingProperties, tokenString, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(tokenString, result!.Token);
        }

        [Fact]
        public async Task GetByTokenAsync_ExceptionThrown_LogsAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            _mockCollection
                .Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<RefreshToken>>(),
                    It.IsAny<FindOptions<RefreshToken, RefreshToken>>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Query error"));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() =>
                _repository.GetByTokenAsync(loggingProperties, "token123", CancellationToken.None));
        }

        [Fact]
        public async Task DeleteByTokenAsync_Successful_CallsDeleteOne()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var tokenString = "token123";
            var mockDeleteResult = new DeleteResult.Acknowledged(1);

            _mockCollection
                .Setup(c => c.DeleteOneAsync(
                    It.IsAny<FilterDefinition<RefreshToken>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockDeleteResult);

            // Act
            await _repository.DeleteByTokenAsync(loggingProperties, tokenString, CancellationToken.None);

            // Assert
            _mockCollection.Verify(c => c.DeleteOneAsync(
                It.IsAny<FilterDefinition<RefreshToken>>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteByTokenAsync_ExceptionThrown_LogsAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();

            _mockCollection
                .Setup(c => c.DeleteOneAsync(
                    It.IsAny<FilterDefinition<RefreshToken>>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Delete error"));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() =>
                _repository.DeleteByTokenAsync(loggingProperties, "token123", CancellationToken.None));
        }

        private Mock<IAsyncCursor<RefreshToken>> SetupMockCursor(List<RefreshToken> list)
        {
            var mockCursor = new Mock<IAsyncCursor<RefreshToken>>();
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
