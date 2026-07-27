using leadtracker.Application.DTOs.Common;
using leadtracker.Application.Interfaces.Repositories;
using leadtracker.Application.Interfaces.Services;
using leadtracker.Domain.Common;
using leadtracker.Domain.Entities;
using leadtracker.Domain.Enums;
using leadtracker.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Moq;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace leadtracker.Infrastructure.Tests.Services
{
    public class JwtUtilsTests
    {
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly Mock<IRefreshTokenRepository> _mockRefreshTokenRepository;
        private readonly JwtUtils _jwtUtils;
        private const string TestSecret = "super_secret_key_12345_67890_abcde";
        private const string TestAudience = "TestAudience";

        public JwtUtilsTests()
        {
            _mockConfiguration = new Mock<IConfiguration>();
            _mockRefreshTokenRepository = new Mock<IRefreshTokenRepository>();
            _mockConfiguration.Setup(c => c[Constants.Jwt.Secret]).Returns(TestSecret);
            _mockConfiguration.Setup(c => c[Constants.Jwt.Audience]).Returns(TestAudience);
            _mockConfiguration.Setup(c => c[Constants.Jwt.AccessTokenTtl]).Returns("15");
            _mockConfiguration.Setup(c => c[Constants.Jwt.RefreshTokenTtl]).Returns("2");
            _jwtUtils = new JwtUtils(_mockConfiguration.Object, _mockRefreshTokenRepository.Object);
        }

        [Fact]
        public void GeneratedJwtToken_ValidUser_ReturnsTokenDto()
        {
            // Arrange
            var user = new Users
            {
                Id = "user-123",
                Role = UserRole.Admin
            };

            // Act
            var result = _jwtUtils.GeneratedJwtToken(user);

            // Assert
            Assert.NotNull(result);
            Assert.False(string.IsNullOrWhiteSpace(result.Token));
            Assert.True(result.ValidTo > DateTime.UtcNow);
        }

        [Fact]
        public void ValidateJwtToken_EmptyToken_ReturnsNull()
        {
            // Act & Assert
            Assert.Null(_jwtUtils.ValidateJwtToken(""));
            Assert.Null(_jwtUtils.ValidateJwtToken(null!));
        }

        [Fact]
        public void ValidateJwtToken_MissingSecret_ReturnsNull()
        {
            // Arrange
            var mockConfig = new Mock<IConfiguration>();
            mockConfig.Setup(c => c[Constants.Jwt.Secret]).Returns((string?)null);
            var jwtUtilsNoSecret = new JwtUtils(mockConfig.Object, _mockRefreshTokenRepository.Object);

            // Act & Assert
            Assert.Null(jwtUtilsNoSecret.ValidateJwtToken("some-token"));
        }

        [Fact]
        public void ValidateJwtToken_InvalidToken_ReturnsNull()
        {
            // Act & Assert
            Assert.Null(_jwtUtils.ValidateJwtToken("invalid.token.value"));
        }

        [Fact]
        public void ValidateJwtToken_ValidToken_ReturnsAuthUser()
        {
            // Arrange
            var signedToken = GenerateSignedToken("user-123", "Admin");

            // Act
            var result = _jwtUtils.ValidateJwtToken(signedToken);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("user-123", result!.UserId);
            Assert.Equal(UserRole.Admin, result.Role);
        }

        [Fact]
        public void ValidateJwtToken_ValidTokenWithInvalidRole_FallsBackToUserRole()
        {
            // Arrange
            var signedToken = GenerateSignedToken("user-456", "SuperDuperRole");

            // Act
            var result = _jwtUtils.ValidateJwtToken(signedToken);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("user-456", result!.UserId);
            Assert.Equal(UserRole.SaleRep, result.Role);
        }

        [Fact]
        public void ValidateJwtToken_ValidTokenNoRole_FallsBackToUserRole()
        {
            // Arrange
            var signedToken = GenerateSignedToken("user-789", null);

            // Act
            var result = _jwtUtils.ValidateJwtToken(signedToken);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("user-789", result!.UserId);
            Assert.Equal(UserRole.SaleRep, result.Role);
        }

        [Fact]
        public async Task GenerateRefreshTokenAsync_ValidParameters_ReturnsRefreshToken()
        {
            // Arrange
            var user = new Users { Id = "user-123" };
            var ip = "127.0.0.1";

            _mockRefreshTokenRepository
                .Setup(r => r.GetByTokenAsync(It.IsAny<LoggingProperties>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((RefreshToken?)null);

            // Act
            var result = await _jwtUtils.GenerateRefreshTokenAsync(ip, user, cancellationToken: CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("user-123", result.UserId);
            Assert.Equal(ip, result.IpAddress);
            Assert.False(string.IsNullOrWhiteSpace(result.Token));
            Assert.True(result.Expires > DateTime.UtcNow);
        }

        [Fact]
        public async Task GenerateRefreshTokenAsync_WithSpecificExpires_ReturnsRefreshTokenWithThatExpires()
        {
            // Arrange
            var user = new Users { Id = "user-123" };
            var ip = "127.0.0.1";
            var expectedExpires = DateTime.UtcNow.AddHours(5);

            _mockRefreshTokenRepository
                .Setup(r => r.GetByTokenAsync(It.IsAny<LoggingProperties>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((RefreshToken?)null);

            // Act
            var result = await _jwtUtils.GenerateRefreshTokenAsync(ip, user, expectedExpires, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("user-123", result.UserId);
            Assert.Equal(ip, result.IpAddress);
            Assert.Equal(expectedExpires, result.Expires);
        }

        [Fact]
        public async Task GenerateRefreshTokenAsync_OnCollision_LoopsAndReturnsUniqueToken()
        {
            // Arrange
            var user = new Users { Id = "user-123" };
            var ip = "127.0.0.1";

            // Set up sequence: First call returns an existing RefreshToken (collision), second call returns null (unique)
            _mockRefreshTokenRepository
                .SetupSequence(r => r.GetByTokenAsync(It.IsAny<LoggingProperties>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RefreshToken { Token = "collided_token" })
                .ReturnsAsync((RefreshToken?)null);

            // Act
            var result = await _jwtUtils.GenerateRefreshTokenAsync(ip, user, cancellationToken: CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("user-123", result.UserId);
            Assert.Equal(ip, result.IpAddress);
            Assert.False(string.IsNullOrWhiteSpace(result.Token));
            _mockRefreshTokenRepository.Verify(r => r.GetByTokenAsync(It.IsAny<LoggingProperties>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        }

        private string GenerateSignedToken(string userId, string? role)
        {
            var key = Encoding.ASCII.GetBytes(TestSecret);
            var authClaims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId)
            };
            if (role != null)
            {
                authClaims.Add(new Claim("role", role));
            }
            var signingCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature);
            var tokenHandler = new JwtSecurityToken(
                issuer: TestSecret,
                audience: TestAudience,
                expires: DateTime.UtcNow.AddMinutes(15),
                claims: authClaims,
                signingCredentials: signingCredentials
            );
            return new JwtSecurityTokenHandler().WriteToken(tokenHandler);
        }
    }
}
