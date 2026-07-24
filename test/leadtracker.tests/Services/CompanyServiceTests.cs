using leadtracker.Api.Common;
using leadtracker.Api.Encryption;
using leadtracker.Api.Model.Common;
using leadtracker.Api.Model.Entity;
using leadtracker.Api.Repository.Interfaces;
using LeadTracker.Exceptions;
using LeadTracker.Logging;
using LeadTracker.Model.RequestDto;
using LeadTracker.Services;
using leadtracker.Api.Model.Enum;
using Moq;
using System;
using System.Net;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = LeadTracker.Logging.ILoggerProvider;

using LeadTracker.Services.Interface;

namespace test.Services
{
    public class CompanyServiceTests
    {
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly Mock<ICompanyRepository> _mockCompanyRepository;
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly Mock<IEncryption> _mockEncryption;
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly CompanyService _service;
        private readonly LoggingProperties _loggingProperties;

        public CompanyServiceTests()
        {
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();
            _mockCompanyRepository = new Mock<ICompanyRepository>();
            _mockUserRepository = new Mock<IUserRepository>();
            _mockEncryption = new Mock<IEncryption>();
            _mockUserService = new Mock<IUserService>();
            _mockEmailService = new Mock<IEmailService>();

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<CompanyService>())
                .Returns(_mockLogger.Object);

            _mockEncryption
                .Setup(e => e.EncryptString(It.IsAny<string>()))
                .Returns((string s) => s + "_encrypted");

            _service = new CompanyService(
                _mockCompanyRepository.Object,
                _mockUserRepository.Object,
                _mockEncryption.Object,
                _mockUserService.Object,
                _mockEmailService.Object,
                _mockLoggerProvider.Object);

            _loggingProperties = new LoggingProperties
            {
                CorrelationId = Guid.NewGuid(),
                EndPoint = "/api/v1/Company",
                HttpMethod = "POST",
                UserID = "test-user-id"
            };
        }

        private CompanyRegisterDto GetSampleDto() => new CompanyRegisterDto
        {
            FirstName = "John",
            LastName = "Doe",
            Email = "admin@mycompany.com",
            Designation = "Manager",
            PhoneCode = "+1",
            PhoneNumber = "1234567890",
            Password = "Password123",
            CompanyName = "My Company",
            CompanyEmail = "info@mycompany.com",
            CompanyPhoneCode = "+1",
            CompanyPhoneNumber = "0987654321",
            Street1 = "123 Main St",
            Street2 = "Apt 4B",
            Landmark = "Near Park",
            City = "New York",
            State = "NY",
            PinCode = "10001",
            Country = "USA",
            Currency = "USD"
        };

        [Fact]
        public async Task RegisterCompanyAsync_DuplicateCompanyName_ThrowsConflictException()
        {
            // Arrange
            var dto = GetSampleDto();
            _mockCompanyRepository
                .Setup(r => r.GetByNameAsync(_loggingProperties, dto.CompanyName, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Company { Id = "c1", CompanyName = dto.CompanyName });

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.RegisterCompanyAsync(_loggingProperties, dto, CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.Conflict, ex.StatusCode);
            _mockCompanyRepository.Verify(r => r.CreateAsync(It.IsAny<LoggingProperties>(), It.IsAny<Company>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task RegisterCompanyAsync_DuplicateCompanyEmail_ThrowsConflictException()
        {
            // Arrange
            var dto = GetSampleDto();
            _mockCompanyRepository
                .Setup(r => r.GetByNameAsync(_loggingProperties, dto.CompanyName, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Company)null);
            _mockCompanyRepository
                .Setup(r => r.GetByEmailAsync(_loggingProperties, dto.CompanyEmail, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Company { Id = "c1", CompanyEmail = dto.CompanyEmail });

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.RegisterCompanyAsync(_loggingProperties, dto, CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.Conflict, ex.StatusCode);
            _mockCompanyRepository.Verify(r => r.CreateAsync(It.IsAny<LoggingProperties>(), It.IsAny<Company>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task RegisterCompanyAsync_DuplicateUserEmail_ThrowsConflictException()
        {
            // Arrange
            var dto = GetSampleDto();
            _mockCompanyRepository
                .Setup(r => r.GetByNameAsync(_loggingProperties, dto.CompanyName, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Company)null);
            _mockCompanyRepository
                .Setup(r => r.GetByEmailAsync(_loggingProperties, dto.CompanyEmail, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Company)null);
            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(_loggingProperties, dto.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Users { Id = "u1", Email = dto.Email });

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.RegisterCompanyAsync(_loggingProperties, dto, CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.Conflict, ex.StatusCode);
            _mockCompanyRepository.Verify(r => r.CreateAsync(It.IsAny<LoggingProperties>(), It.IsAny<Company>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task RegisterCompanyAsync_ValidData_CreatesCompanyAndUser()
        {
            // Arrange
            var dto = GetSampleDto();
            _mockCompanyRepository
                .Setup(r => r.GetByNameAsync(_loggingProperties, dto.CompanyName, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Company)null);
            _mockCompanyRepository
                .Setup(r => r.GetByEmailAsync(_loggingProperties, dto.CompanyEmail, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Company)null);
            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(_loggingProperties, dto.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Users)null);

            // Act
            var result = await _service.RegisterCompanyAsync(_loggingProperties, dto, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(dto.CompanyName, result.CompanyName);
            Assert.Equal(dto.CompanyEmail, result.CompanyEmail);
            Assert.Equal(CompanyStatus.IsActive, result.Status);

            _mockCompanyRepository.Verify(r => r.CreateAsync(_loggingProperties, It.Is<Company>(c => c.CompanyName == dto.CompanyName), It.IsAny<CancellationToken>()), Times.Once);
            _mockUserService.Verify(s => s.CreateUserAsync(_loggingProperties, It.Is<Users>(u => u.Email == dto.Email && u.Role == UserRole.Admin), It.IsAny<CancellationToken>()), Times.Once);
            _mockEmailService.Verify(e => e.SendInviteEmailAsync(_loggingProperties, dto.Email, It.Is<string>(link => link.Contains("Welcome")), It.IsAny<CancellationToken>()), Times.Once);
            _mockEmailService.Verify(e => e.SendInviteEmailAsync(_loggingProperties, It.Is<string>(mail => mail.Contains("dummy")), It.Is<string>(link => link.Contains("Welcome")), It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        }

        [Fact]
        public async Task RegisterCompanyAsync_UserCreationFails_RollsBackCompanyAndThrowsException()
        {
            // Arrange
            var dto = GetSampleDto();
            _mockCompanyRepository
                .Setup(r => r.GetByNameAsync(_loggingProperties, dto.CompanyName, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Company)null);
            _mockCompanyRepository
                .Setup(r => r.GetByEmailAsync(_loggingProperties, dto.CompanyEmail, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Company)null);
            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(_loggingProperties, dto.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Users)null);

            _mockUserService
                .Setup(s => s.CreateUserAsync(It.IsAny<LoggingProperties>(), It.IsAny<Users>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database insertion error"));

            // Act & Assert
            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _service.RegisterCompanyAsync(_loggingProperties, dto, CancellationToken.None));
            Assert.Equal("Database insertion error", ex.Message);

            // Verify company creation was called, and then rollback deletion was called
            _mockCompanyRepository.Verify(r => r.CreateAsync(_loggingProperties, It.Is<Company>(c => c.CompanyName == dto.CompanyName), It.IsAny<CancellationToken>()), Times.Once);
            _mockCompanyRepository.Verify(r => r.DeleteAsync(_loggingProperties, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetCompanyByIdAsync_CompanyExists_ReturnsCompany()
        {
            // Arrange
            var companyId = "c123";
            var company = new Company { Id = companyId, CompanyName = "Test Comp" };
            _mockCompanyRepository
                .Setup(r => r.GetByIdAsync(_loggingProperties, companyId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(company);

            // Act
            var result = await _service.GetCompanyByIdAsync(_loggingProperties, companyId, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(companyId, result.Id);
        }

        [Fact]
        public async Task GetCompanyByIdAsync_CompanyDoesNotExist_ReturnsNull()
        {
            // Arrange
            var companyId = "c123";
            _mockCompanyRepository
                .Setup(r => r.GetByIdAsync(_loggingProperties, companyId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Company)null);

            // Act
            var result = await _service.GetCompanyByIdAsync(_loggingProperties, companyId, CancellationToken.None);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task UpdateCompanyAsync_CompanyDoesNotExist_ThrowsNotFoundException()
        {
            // Arrange
            var companyId = "c123";
            var dto = GetSampleDto();
            _mockCompanyRepository
                .Setup(r => r.GetByIdAsync(_loggingProperties, companyId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Company)null);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.UpdateCompanyAsync(_loggingProperties, companyId, dto, CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.NotFound, ex.StatusCode);
        }

        [Fact]
        public async Task UpdateCompanyAsync_DuplicateCompanyName_ThrowsConflictException()
        {
            // Arrange
            var companyId = "c123";
            var dto = GetSampleDto();
            var existingCompany = new Company { Id = companyId, CompanyName = "Old Name" };
            _mockCompanyRepository
                .Setup(r => r.GetByIdAsync(_loggingProperties, companyId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingCompany);
            _mockCompanyRepository
                .Setup(r => r.GetByNameAsync(_loggingProperties, dto.CompanyName, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Company { Id = "other_company", CompanyName = dto.CompanyName });

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.UpdateCompanyAsync(_loggingProperties, companyId, dto, CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.Conflict, ex.StatusCode);
        }

        [Fact]
        public async Task UpdateCompanyAsync_ValidData_UpdatesCompanyAndAdminUser()
        {
            // Arrange
            var companyId = "c123";
            var dto = GetSampleDto();
            var existingCompany = new Company
            {
                Id = companyId,
                CompanyName = "Old Name",
                CompanyEmail = "old@company.com",
                Address = new List<AddressDto>()
            };
            var existingAdmin = new Users
            {
                Id = "u1",
                Email = "oldadmin@company.com",
                Role = UserRole.Admin,
                CompanyId = companyId
            };

            _mockCompanyRepository
                .Setup(r => r.GetByIdAsync(_loggingProperties, companyId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingCompany);
            _mockUserRepository
                .Setup(r => r.GetPrimaryUserByCompanyIdAsync(_loggingProperties, companyId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingAdmin);

            // Act
            var result = await _service.UpdateCompanyAsync(_loggingProperties, companyId, dto, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(dto.CompanyName, result.CompanyName);
            Assert.Equal(dto.CompanyEmail, result.CompanyEmail);

            _mockCompanyRepository.Verify(r => r.UpdateAsync(_loggingProperties, existingCompany, It.IsAny<CancellationToken>()), Times.Once);
            _mockUserRepository.Verify(r => r.UpdateAsync(_loggingProperties, existingAdmin, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteCompanyAsync_CompanyDoesNotExist_ThrowsNotFoundException()
        {
            // Arrange
            var companyId = "c123";
            _mockCompanyRepository
                .Setup(r => r.GetByIdAsync(_loggingProperties, companyId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Company)null);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.DeleteCompanyAsync(_loggingProperties, companyId, CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.NotFound, ex.StatusCode);
        }

        [Fact]
        public async Task DeleteCompanyAsync_CompanyExists_DeletesCompanyAndUsers()
        {
            // Arrange
            var companyId = "c123";
            var company = new Company { Id = companyId };
            var users = new List<Users> { new Users { Id = "u1", CompanyId = companyId } };

            _mockCompanyRepository
                .Setup(r => r.GetByIdAsync(_loggingProperties, companyId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(company);
            _mockUserRepository
                .Setup(r => r.GetUsersByCompanyIdAsync(_loggingProperties, companyId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(users);

            // Act
            await _service.DeleteCompanyAsync(_loggingProperties, companyId, CancellationToken.None);

            // Assert
            _mockUserRepository.Verify(r => r.DeleteAsync(_loggingProperties, "u1", It.IsAny<CancellationToken>()), Times.Once);
            _mockCompanyRepository.Verify(r => r.DeleteAsync(_loggingProperties, companyId, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetCompaniesAsync_ValidFilter_ReturnsCompanies()
        {
            // Arrange
            var filter = new CompanyFilterDto { CompanyName = "Test" };
            var list = new List<Company> { new Company { Id = "1", CompanyName = "Test Company" } };

            _mockCompanyRepository
                .Setup(r => r.GetCompaniesAsync(_loggingProperties, filter, It.IsAny<CancellationToken>()))
                .ReturnsAsync(list);

            // Act
            var result = await _service.GetCompaniesAsync(_loggingProperties, filter, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Single(result);
            Assert.Equal("Test Company", result[0].CompanyName);
        }
    }
}
