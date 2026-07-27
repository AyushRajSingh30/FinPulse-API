using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using leadtracker.Infrastructure.Healthchecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Driver;
using Moq;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace leadtracker.Infrastructure.Tests.Healthchecks
{
    public class HealthcheckTests
    {
        [Fact]
        public async Task MongoDbHealth_Healthy_ReturnsHealthyResult()
        {
            // Arrange
            var mockClient = new Mock<IMongoClient>();
            var mockCursor = new Mock<IAsyncCursor<string>>();
            mockClient
                .Setup(c => c.ListDatabaseNamesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockCursor.Object);

            var healthCheck = new MongoDbHealth(mockClient.Object);
            var context = new HealthCheckContext();

            // Act
            var result = await healthCheck.CheckHealthAsync(context);

            // Assert
            Assert.Equal(HealthStatus.Healthy, result.Status);
            Assert.Equal("MongoDB is healthy.", result.Description);
        }

        [Fact]
        public async Task MongoDbHealth_Unhealthy_ReturnsUnhealthyResult()
        {
            // Arrange
            var mockClient = new Mock<IMongoClient>();
            mockClient
                .Setup(c => c.ListDatabaseNamesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database connection timeout"));

            var healthCheck = new MongoDbHealth(mockClient.Object);
            var context = new HealthCheckContext();

            // Act
            var result = await healthCheck.CheckHealthAsync(context);

            // Assert
            Assert.Equal(HealthStatus.Unhealthy, result.Status);
            Assert.Equal("MongoDB is unavailable.", result.Description);
            Assert.NotNull(result.Exception);
            Assert.Equal("Database connection timeout", result.Exception.Message);
        }

        [Fact]
        public async Task AzureBlobHealth_Healthy_ReturnsHealthyResult()
        {
            // Arrange
            var mockClient = new Mock<BlobServiceClient>();
            var mockResponse = new Mock<Response<BlobServiceProperties>>();
            mockClient
                .Setup(c => c.GetPropertiesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResponse.Object);

            var healthCheck = new AzureBlobHealth(mockClient.Object);
            var context = new HealthCheckContext();

            // Act
            var result = await healthCheck.CheckHealthAsync(context);

            // Assert
            Assert.Equal(HealthStatus.Healthy, result.Status);
            Assert.Equal("Azure Blob Storage is reachable.", result.Description);
        }

        [Fact]
        public async Task AzureBlobHealth_Unhealthy_ReturnsUnhealthyResult()
        {
            // Arrange
            var mockClient = new Mock<BlobServiceClient>();
            mockClient
                .Setup(c => c.GetPropertiesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Azure storage service unavailable"));

            var healthCheck = new AzureBlobHealth(mockClient.Object);
            var context = new HealthCheckContext();

            // Act
            var result = await healthCheck.CheckHealthAsync(context);

            // Assert
            Assert.Equal(HealthStatus.Unhealthy, result.Status);
            Assert.Equal("Azure Blob Storage is not reachable.", result.Description);
            Assert.NotNull(result.Exception);
            Assert.Equal("Azure storage service unavailable", result.Exception.Message);
        }
    }
}
