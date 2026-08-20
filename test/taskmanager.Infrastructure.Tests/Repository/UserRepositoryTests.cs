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
    public class UserRepositoryTests
    {
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly Mock<IMongoClient> _mockMongoClient;
        private readonly Mock<IMongoDatabase> _mockMongoDatabase;
        private readonly Mock<IMongoCollection<Users>> _mockCollection;
        private readonly UserRepository _repository;

        public UserRepositoryTests()
        {
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();
            _mockConfiguration = new Mock<IConfiguration>();
            _mockMongoClient = new Mock<IMongoClient>();
            _mockMongoDatabase = new Mock<IMongoDatabase>();
            _mockCollection = new Mock<IMongoCollection<Users>>();

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<UserRepository>())
                .Returns(_mockLogger.Object);

            _mockConfiguration
                .Setup(c => c[Constants.MongoDb.DatabaseName])
                .Returns("TestDb");

            _mockMongoClient
                .Setup(c => c.GetDatabase("TestDb", null))
                .Returns(_mockMongoDatabase.Object);

            _mockMongoDatabase
                .Setup(db => db.GetCollection<Users>(Constants.Collection.Users, null))
                .Returns(_mockCollection.Object);

            _repository = new UserRepository(_mockLoggerProvider.Object, _mockConfiguration.Object, _mockMongoClient.Object);
        }

        [Fact]
        public async Task GetByIdAsync_UserExists_ReturnsUser()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var userId = "user123";
            var user = new Users { Id = userId, Email = "test@user.com" };

            var mockCursor = SetupMockCursor(new List<Users> { user });

            _mockCollection
                .Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<Users>>(),
                    It.IsAny<FindOptions<Users, Users>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockCursor.Object);

            // Act
            var result = await _repository.GetByIdAsync(loggingProperties, userId, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(userId, result!.Id);
        }

        [Fact]
        public async Task GetByIdAsync_UserDoesNotExist_ReturnsNull()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var mockCursor = SetupMockCursor(new List<Users>());

            _mockCollection
                .Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<Users>>(),
                    It.IsAny<FindOptions<Users, Users>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockCursor.Object);

            // Act
            var result = await _repository.GetByIdAsync(loggingProperties, "nonexistent", CancellationToken.None);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task GetByIdAsync_ExceptionThrown_LogsAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            _mockCollection
                .Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<Users>>(),
                    It.IsAny<FindOptions<Users, Users>>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database connection lost"));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() =>
                _repository.GetByIdAsync(loggingProperties, "user123", CancellationToken.None));

            _mockLogger.Verify(
                l => l.Error(It.IsAny<string>(), nameof(_repository.GetByIdAsync), "Database connection lost"),
                Times.Once
            );
        }

        [Fact]
        public async Task GetByEmailAsync_UserExists_ReturnsUser()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var email = "test@user.com";
            var user = new Users { Id = "123", Email = email };

            var mockCursor = SetupMockCursor(new List<Users> { user });

            _mockCollection
                .Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<Users>>(),
                    It.IsAny<FindOptions<Users, Users>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockCursor.Object);

            // Act
            var result = await _repository.GetByEmailAsync(loggingProperties, email, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(email, result!.Email);
        }

        [Fact]
        public async Task GetByEmailAsync_ExceptionThrown_LogsAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            _mockCollection
                .Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<Users>>(),
                    It.IsAny<FindOptions<Users, Users>>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database connection lost"));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() =>
                _repository.GetByEmailAsync(loggingProperties, "test@user.com", CancellationToken.None));
        }

        [Fact]
        public async Task CreateAsync_Successful_CallsInsertOne()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var user = new Users { Id = "123", Email = "test@user.com" };

            _mockCollection
                .Setup(c => c.InsertOneAsync(user, It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _repository.CreateAsync(loggingProperties, user, CancellationToken.None);

            // Assert
            _mockCollection.Verify(c => c.InsertOneAsync(user, It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_ExceptionThrown_LogsAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var user = new Users { Id = "123", Email = "test@user.com" };

            _mockCollection
                .Setup(c => c.InsertOneAsync(user, It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Insert failed"));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() =>
                _repository.CreateAsync(loggingProperties, user, CancellationToken.None));
        }

        [Fact]
        public async Task UpdateAsync_Successful_CallsReplaceOne()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var user = new Users { Id = "123", Email = "test@user.com" };
            var mockResult = new Mock<ReplaceOneResult>();

            _mockCollection
                .Setup(c => c.ReplaceOneAsync(
                    It.IsAny<FilterDefinition<Users>>(),
                    user,
                    It.IsAny<ReplaceOptions>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResult.Object);

            // Act
            await _repository.UpdateAsync(loggingProperties, user, CancellationToken.None);

            // Assert
            _mockCollection.Verify(c => c.ReplaceOneAsync(
                It.IsAny<FilterDefinition<Users>>(),
                user,
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_ExceptionThrown_LogsAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var user = new Users { Id = "123" };

            _mockCollection
                .Setup(c => c.ReplaceOneAsync(
                    It.IsAny<FilterDefinition<Users>>(),
                    user,
                    It.IsAny<ReplaceOptions>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Replace failed"));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() =>
                _repository.UpdateAsync(loggingProperties, user, CancellationToken.None));
        }

        [Fact]
        public async Task DeleteAsync_DeletedCountGreaterThanZero_ReturnsTrue()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var userId = "123";
            var mockDeleteResult = new DeleteResult.Acknowledged(1);

            _mockCollection
                .Setup(c => c.DeleteOneAsync(
                    It.IsAny<FilterDefinition<Users>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockDeleteResult);

            // Act
            var result = await _repository.DeleteAsync(loggingProperties, userId, CancellationToken.None);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public async Task DeleteAsync_DeletedCountZero_ReturnsFalse()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var mockDeleteResult = new DeleteResult.Acknowledged(0);

            _mockCollection
                .Setup(c => c.DeleteOneAsync(
                    It.IsAny<FilterDefinition<Users>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockDeleteResult);

            // Act
            var result = await _repository.DeleteAsync(loggingProperties, "123", CancellationToken.None);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task DeleteAsync_ExceptionThrown_LogsAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();

            _mockCollection
                .Setup(c => c.DeleteOneAsync(
                    It.IsAny<FilterDefinition<Users>>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Delete failed"));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() =>
                _repository.DeleteAsync(loggingProperties, "123", CancellationToken.None));
        }

        private Mock<IAsyncCursor<Users>> SetupMockCursor(List<Users> list)
        {
            var mockCursor = new Mock<IAsyncCursor<Users>>();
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
