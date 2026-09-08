using taskmanager.Domain.Entities;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;

namespace taskmanager.Application.Interfaces.Repositories
{
    /// <summary>
    /// Repository interface for performing database persistence operations on Company entities.
    /// </summary>
    public interface ICompanyRepository
    {
        /// <summary>
        /// Asynchronously creates a new company.
        /// </summary>
        Task CreateAsync(LoggingProperties loggingProperties, Company company, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously finds a company by their ID.
        /// </summary>
        Task<Company?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously finds a company by their name.
        /// </summary>
        Task<Company?> GetByNameAsync(LoggingProperties loggingProperties, string name, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously finds a company by their email.
        /// </summary>
        Task<Company?> GetByEmailAsync(LoggingProperties loggingProperties, string email, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves all companies matching the filter criteria along with total count.
        /// </summary>
        Task<(List<CompanyListDto> Items, long TotalCount)> GetCompaniesAsync(LoggingProperties loggingProperties, CompanyFilterDto filter, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously updates an existing company.
        /// </summary>
        Task UpdateAsync(LoggingProperties loggingProperties, Company company, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously deletes a company by their ID.
        /// </summary>
        Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
