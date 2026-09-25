using taskmanager.Domain.Entities;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;

namespace taskmanager.Application.Interfaces.Services
{
    /// <summary>
    /// Service interface for company onboarding, registration, profile management, and account deletion.
    /// </summary>
    public interface ICompanyService
    {
        /// <summary>
        /// Registers a company and its associated primary user as an Admin.
        /// </summary>
        Task<Company> RegisterCompanyAsync(LoggingProperties loggingProperties, CompanyRegisterDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a company by its unique ID.
        /// </summary>
        Task<Company?> GetCompanyByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves all companies matching the filter criteria.
        /// </summary>
        Task<ListResponseDto> GetCompaniesAsync(LoggingProperties loggingProperties, CompanyFilterDto filter, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates a company and its associated primary user's details.
        /// </summary>
        Task<Company> UpdateCompanyAsync(LoggingProperties loggingProperties, string id, CompanyRegisterDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes a company and all of its associated users.
        /// </summary>
        Task DeleteCompanyAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates company details, branding, primary contact, tax and address.
        /// </summary>
        Task<Company> UpdateCompanyDetailsAsync(LoggingProperties loggingProperties, string id, CompanyUpdateDetailsDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves quota and usage statistics for a company.
        /// </summary>
        Task<CompanyStatsDto> GetCompanyStatsAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
