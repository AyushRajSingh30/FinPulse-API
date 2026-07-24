using leadtracker.Api.Common;
using leadtracker.Api.Model.Enum;
using leadtracker.Api.Encryption;
using leadtracker.Api.Model.Common;
using leadtracker.Api.Model.Entity;
using leadtracker.Api.Repository.Interfaces;
using LeadTracker.Exceptions;
using LeadTracker.Logging;
using LeadTracker.Model.RequestDto;
using LeadTracker.Services.Interface;
using System.Diagnostics;

namespace LeadTracker.Services
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = Logging.ILoggerProvider;

    public class CompanyService : ICompanyService
    {
        private readonly ICompanyRepository _companyRepository;
        private readonly IUserRepository _userRepository;
        private readonly IEncryption _encryption;
        private readonly IUserService _userService;
        private readonly IEmailService _emailService;
        private readonly ILogger _logger;

        private static readonly List<string> DummyEmailList = new()
        {
            "admin-dummy-1@example.com",
            "admin-dummy-2@example.com",
            "support-dummy@example.com"
        };

        public CompanyService(
            ICompanyRepository companyRepository,
            IUserRepository userRepository,
            IEncryption encryption,
            IUserService userService,
            IEmailService emailService,
            ILoggerProvider logger)
        {
            _companyRepository = companyRepository;
            _userRepository = userRepository;
            _encryption = encryption;
            _userService = userService;
            _emailService = emailService;
            _logger = logger.GetLogger<CompanyService>();
        }

        public async Task<Company> RegisterCompanyAsync(LoggingProperties loggingProperties, CompanyRegisterDto dto, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(RegisterCompanyAsync), watch.ElapsedMilliseconds);

                // 1. Validate Company Name Uniqueness
                var existingCompanyByName = await _companyRepository.GetByNameAsync(loggingProperties, dto.CompanyName, cancellationToken);
                if (existingCompanyByName != null)
                {
                    throw AppException.Conflict(string.Format(AppMessage.CompanyConflictFormat, dto.CompanyName));
                }

                // 2. Validate Company Email Uniqueness
                var existingCompanyByEmail = await _companyRepository.GetByEmailAsync(loggingProperties, dto.CompanyEmail, cancellationToken);
                if (existingCompanyByEmail != null)
                {
                    throw AppException.Conflict(string.Format(AppMessage.CompanyConflictFormat, dto.CompanyEmail));
                }

                // 3. Validate Primary User Email Uniqueness
                var existingUser = await _userRepository.GetByEmailAsync(loggingProperties, dto.Email, cancellationToken);
                if (existingUser != null)
                {
                    throw AppException.Conflict(string.Format(AppMessage.UserEmailConflictFormat, dto.Email));
                }

                // 4. Create Address
                var address = new AddressDto
                {
                    Street1 = dto.Street1,
                    Street2 = dto.Street2,
                    Landmark = dto.Landmark,
                    City = dto.City,
                    State = dto.State,
                    PinCode = dto.PinCode,
                    Country = dto.Country,
                    IsPrimary = true,
                    CreatedOn = DateTime.UtcNow,
                    ModifiedOn = DateTime.UtcNow,
                    CreatedBy = loggingProperties.UserID,
                    ModifiedBy = loggingProperties.UserID
                };

                // 5. Create Company
                var company = new Company
                {
                    CompanyName = dto.CompanyName,
                    CompanyEmail = dto.CompanyEmail,
                    PhoneCode = dto.CompanyPhoneCode,
                    PhoneNumber = dto.CompanyPhoneNumber ?? string.Empty,
                    Address = new List<AddressDto> { address },
                    GstNumber = dto.GstNumber ?? string.Empty,
                    Status = CompanyStatus.IsActive,
                    StatusComment = "Initial Registration",
                    LogoUrl = string.Empty,
                    Currency = dto.Currency,
                    CreatedOn = DateTime.UtcNow,
                    ModifiedOn = DateTime.UtcNow,
                    CreatedBy = loggingProperties.UserID,
                    ModifiedBy = loggingProperties.UserID
                };

                await _companyRepository.CreateAsync(loggingProperties, company, cancellationToken);

                // 6. Create Primary User (Admin)
                var user = new Users
                {
                    FName = dto.FirstName,
                    LName = dto.LastName,
                    Email = dto.Email,
                    Password = _encryption.EncryptString(dto.Password),
                    Role = UserRole.Admin,
                    Status = UserStatus.Active,
                    PhoneCode = dto.PhoneCode,
                    PhoneNumber = dto.PhoneNumber,
                    CompanyId = company.Id,
                    Designation = dto.Designation,
                    CreatedOn = DateTime.UtcNow,
                    ModifiedOn = DateTime.UtcNow,
                    PasswordUpdateOn = DateTime.UtcNow,
                    LastLogin = DateTime.UtcNow,
                    CreatedBy = loggingProperties.UserID,
                    ModifiedBy = loggingProperties.UserID
                };

                try
                {
                    await _userService.CreateUserAsync(loggingProperties, user, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.Enrich(loggingProperties)
                        .Error("User creation failed, performing rollback by deleting Company '{CompanyId}'. Error: {Error}", company.Id, ex.Message);
                    
                    try
                    {
                        await _companyRepository.DeleteAsync(loggingProperties, company.Id, cancellationToken);
                    }
                    catch (Exception deleteEx)
                    {
                        _logger.Enrich(loggingProperties)
                            .Error("Rollback failed: could not delete Company '{CompanyId}'. Error: {Error}", company.Id, deleteEx.Message);
                    }

                    throw;
                }

                // 7. Send welcome emails (dummy emails as notification list)
                try
                {
                    await _emailService.SendInviteEmailAsync(loggingProperties, dto.Email, $"Welcome to {company.CompanyName}", cancellationToken);

                    foreach (var dummyEmail in DummyEmailList)
                    {
                        await _emailService.SendInviteEmailAsync(loggingProperties, dummyEmail, $"Welcome notification for {company.CompanyName}", cancellationToken);
                    }
                }
                catch (Exception emailEx)
                {
                    _logger.Enrich(loggingProperties)
                        .Warning("Failed to send registration confirmation emails: {Error}", emailEx.Message);
                }

                return company;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(RegisterCompanyAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(RegisterCompanyAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<Company?> GetCompanyByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetCompanyByIdAsync), watch.ElapsedMilliseconds);

                return await _companyRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetCompanyByIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetCompanyByIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<List<Company>> GetCompaniesAsync(LoggingProperties loggingProperties, CompanyFilterDto filter, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetCompaniesAsync), watch.ElapsedMilliseconds);

                return await _companyRepository.GetCompaniesAsync(loggingProperties, filter, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetCompaniesAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetCompaniesAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<Company> UpdateCompanyAsync(LoggingProperties loggingProperties, string id, CompanyRegisterDto dto, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(UpdateCompanyAsync), watch.ElapsedMilliseconds);

                // 1. Retrieve Company
                var company = await _companyRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                if (company == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.CompanyNotFoundFormat, id));
                }

                // 2. Validate Company Name Uniqueness if changed
                if (!string.Equals(company.CompanyName, dto.CompanyName, StringComparison.OrdinalIgnoreCase))
                {
                    var existingByName = await _companyRepository.GetByNameAsync(loggingProperties, dto.CompanyName, cancellationToken);
                    if (existingByName != null && existingByName.Id != id)
                    {
                        throw AppException.Conflict(string.Format(AppMessage.CompanyConflictFormat, dto.CompanyName));
                    }
                }

                // 3. Validate Company Email Uniqueness if changed
                if (!string.Equals(company.CompanyEmail, dto.CompanyEmail, StringComparison.OrdinalIgnoreCase))
                {
                    var existingByEmail = await _companyRepository.GetByEmailAsync(loggingProperties, dto.CompanyEmail, cancellationToken);
                    if (existingByEmail != null && existingByEmail.Id != id)
                    {
                        throw AppException.Conflict(string.Format(AppMessage.CompanyConflictFormat, dto.CompanyEmail));
                    }
                }

                // 4. Update Company Fields
                company.CompanyName = dto.CompanyName;
                company.CompanyEmail = dto.CompanyEmail;
                company.PhoneCode = dto.CompanyPhoneCode;
                company.PhoneNumber = dto.CompanyPhoneNumber ?? string.Empty;
                company.GstNumber = dto.GstNumber ?? string.Empty;
                company.Currency = dto.Currency;
                company.ModifiedOn = DateTime.UtcNow;
                company.ModifiedBy = loggingProperties.UserID;

                // Update primary address
                var address = company.Address?.FirstOrDefault();
                if (address == null)
                {
                    address = new AddressDto { IsPrimary = true };
                    company.Address = new List<AddressDto> { address };
                }

                address.Street1 = dto.Street1;
                address.Street2 = dto.Street2;
                address.Landmark = dto.Landmark;
                address.City = dto.City;
                address.State = dto.State;
                address.PinCode = dto.PinCode;
                address.Country = dto.Country;
                address.ModifiedOn = DateTime.UtcNow;
                address.ModifiedBy = loggingProperties.UserID;

                await _companyRepository.UpdateAsync(loggingProperties, company, cancellationToken);

                // 5. Find and Update the primary admin user associated with this company
                var user = await _userRepository.GetPrimaryUserByCompanyIdAsync(loggingProperties, id, cancellationToken);
                if (user != null)
                {
                    // Check if User email changed and is in conflict with another user
                    if (!string.Equals(user.Email, dto.Email, StringComparison.OrdinalIgnoreCase))
                    {
                        var existingUser = await _userRepository.GetByEmailAsync(loggingProperties, dto.Email, cancellationToken);
                        if (existingUser != null && existingUser.Id != user.Id)
                        {
                            throw AppException.Conflict(string.Format(AppMessage.UserEmailConflictFormat, dto.Email));
                        }
                    }

                    user.FName = dto.FirstName;
                    user.LName = dto.LastName;
                    user.Email = dto.Email;
                    user.PhoneCode = dto.PhoneCode;
                    user.PhoneNumber = dto.PhoneNumber;
                    user.Designation = dto.Designation;
                    user.ModifiedOn = DateTime.UtcNow;
                    user.ModifiedBy = loggingProperties.UserID;

                    if (!string.IsNullOrEmpty(dto.Password))
                    {
                        user.Password = _encryption.EncryptString(dto.Password);
                        user.PasswordUpdateOn = DateTime.UtcNow;
                    }

                    await _userRepository.UpdateAsync(loggingProperties, user, cancellationToken);
                }

                return company;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(UpdateCompanyAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(UpdateCompanyAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task DeleteCompanyAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(DeleteCompanyAsync), watch.ElapsedMilliseconds);

                // 1. Validate Company existence
                var company = await _companyRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                if (company == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.CompanyNotFoundFormat, id));
                }

                // 2. Retrieve all users associated with this company
                var users = await _userRepository.GetUsersByCompanyIdAsync(loggingProperties, id, cancellationToken);
                foreach (var user in users)
                {
                    await _userRepository.DeleteAsync(loggingProperties, user.Id, cancellationToken);
                }

                // 3. Delete Company
                await _companyRepository.DeleteAsync(loggingProperties, id, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(DeleteCompanyAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(DeleteCompanyAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
