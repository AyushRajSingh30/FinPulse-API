using leadtracker.Api.Controllers;
using leadtracker.Application.DTOs.Common;
using leadtracker.Application.DTOs.RequestDto;
using leadtracker.Application.DTOs.ResponseDto;
using leadtracker.Application.Interfaces.Services;
using leadtracker.Application.Logging;
using leadtracker.Domain.Common;
using leadtracker.Domain.Entities;
using leadtracker.Domain.Enums;
using leadtracker.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = leadtracker.Application.Interfaces.Services.ILoggerProvider;

namespace leadtracker.Api.Tests.Controller
{
    public class CompanyControllerTests
    {
        private readonly Mock<ICompanyService> _mockCompanyService;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly CompanyController _controller;

        public CompanyControllerTests()
        {
            _mockCompanyService = new Mock<ICompanyService>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<CompanyController>())
                .Returns(_mockLogger.Object);

            _controller = new CompanyController(_mockLoggerProvider.Object, _mockCompanyService.Object)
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

        private CompanyRegisterDto GetSampleDto() => new CompanyRegisterDto
        {
            User = new UserCreateDto
            {
                FName = "John",
                LName = "Doe",
                Email = "admin@mycompany.com",
                Designation = "Manager",
                PhoneCode = "+1",
                PhoneNumber = "1234567890",
                Password = "Password123"
            },
            Company = new CompanyCreateDto
            {
                CompanyName = "My Company",
                CompanyEmail = "info@mycompany.com",
                PhoneCode = "+1",
                PhoneNumber = "0987654321",
                Address = new AddressDto
                {
                    Street1 = "123 Main St",
                    Street2 = "Apt 4B",
                    Landmark = "Near Park",
                    City = "New York",
                    State = "NY",
                    PinCode = "10001",
                    Country = "USA",
                    IsPrimary = true
                }
            }
        };

        [Fact]
        public async Task RegisterCompany_ValidData_ReturnsCreatedWithCompany()
        {
            // Arrange
            var dto = GetSampleDto();
            SetupHttpContext("POST", "/api/v1/Company");
            var company = new Company { Id = "c123", CompanyName = dto.Company.CompanyName };

            _mockCompanyService
                .Setup(s => s.RegisterCompanyAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(company);

            // Act
            var result = await _controller.RegisterCompany(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.Created, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var isErrorProp = value.GetType().GetProperty("isError");
            var dataProp = value.GetType().GetProperty("data");

            Assert.Equal(AppMessage.CompanyCreateSuccess, (string?)messageProp.GetValue(value));
            Assert.False((bool?)isErrorProp.GetValue(value));
            Assert.Equal(company, (Company?)dataProp.GetValue(value));
        }

        [Fact]
        public async Task GetCompanyById_CompanyExists_ReturnsOkWithCompany()
        {
            // Arrange
            string companyId = "c123";
            SetupHttpContext("GET", $"/api/v1/Company/{companyId}");
            var company = new Company { Id = companyId, CompanyName = "My Company" };

            _mockCompanyService
                .Setup(s => s.GetCompanyByIdAsync(It.IsAny<LoggingProperties>(), companyId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(company);

            // Act
            var result = await _controller.GetCompanyById(companyId, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var isErrorProp = value.GetType().GetProperty("isError");
            var dataProp = value.GetType().GetProperty("data");

            Assert.Equal(AppMessage.CompanyFetchSuccess, (string?)messageProp.GetValue(value));
            Assert.False((bool?)isErrorProp.GetValue(value));
            Assert.Equal(company, (Company?)dataProp.GetValue(value));
        }

        [Fact]
        public async Task GetCompanyById_CompanyDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            string companyId = "c123";
            SetupHttpContext("GET", $"/api/v1/Company/{companyId}");

            _mockCompanyService
                .Setup(s => s.GetCompanyByIdAsync(It.IsAny<LoggingProperties>(), companyId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Company)null);

            // Act
            var result = await _controller.GetCompanyById(companyId, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.NotFound, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var isErrorProp = value.GetType().GetProperty("isError");
            Assert.True((bool?)isErrorProp.GetValue(value));
        }

        [Fact]
        public async Task UpdateCompany_ValidData_ReturnsOkWithCompany()
        {
            // Arrange
            string companyId = "c123";
            var dto = GetSampleDto();
            SetupHttpContext("PUT", $"/api/v1/Company/{companyId}");
            var company = new Company { Id = companyId, CompanyName = dto.Company.CompanyName };

            _mockCompanyService
                .Setup(s => s.UpdateCompanyAsync(It.IsAny<LoggingProperties>(), companyId, dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(company);

            // Act
            var result = await _controller.UpdateCompany(companyId, dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var isErrorProp = value.GetType().GetProperty("isError");
            var dataProp = value.GetType().GetProperty("data");

            Assert.Equal(AppMessage.CompanyUpdateSuccess, (string?)messageProp.GetValue(value));
            Assert.False((bool?)isErrorProp.GetValue(value));
            Assert.Equal(company, (Company?)dataProp.GetValue(value));
        }

        [Fact]
        public async Task DeleteCompany_CompanyExists_ReturnsOk()
        {
            // Arrange
            string companyId = "c123";
            SetupHttpContext("DELETE", $"/api/v1/Company/{companyId}");

            _mockCompanyService
                .Setup(s => s.DeleteCompanyAsync(It.IsAny<LoggingProperties>(), companyId, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.DeleteCompany(companyId, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var isErrorProp = value.GetType().GetProperty("isError");

            Assert.Equal(AppMessage.CompanyDeleteSuccess, (string?)messageProp.GetValue(value));
            Assert.False((bool?)isErrorProp.GetValue(value));
        }

        [Fact]
        public async Task GetCompanies_ValidFilter_ReturnsOkWithCompanies()
        {
            // Arrange
            var filter = new CompanyFilterDto { SearchQuery = "Test" };
            SetupHttpContext("GET", "/api/v1/Company");
            var list = new List<Company> { new Company { Id = "1", CompanyName = "Test Company" } };
            var listResponse = new ListResponseDto
            {
                Items = list,
                TotalCount = 1,
                TotalPages = 1
            };

            _mockCompanyService
                .Setup(s => s.GetCompaniesAsync(It.IsAny<LoggingProperties>(), filter, It.IsAny<CancellationToken>()))
                .ReturnsAsync(listResponse);

            // Act
            var result = await _controller.GetCompanies(filter, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var isErrorProp = value.GetType().GetProperty("isError");
            var dataProp = value.GetType().GetProperty("data");

            Assert.Equal(AppMessage.CompanyFetchSuccess, (string?)messageProp.GetValue(value));
            Assert.False((bool?)isErrorProp.GetValue(value));
            Assert.Equal(listResponse, (ListResponseDto?)dataProp.GetValue(value));
        }
    }
}
