using System.Net;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using FinPulse.Api.Authorization.Attributes;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Domain.Common;

namespace FinPulse.Api.Controllers
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = FinPulse.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/v{version:apiVersion}/Finance/categories")]
    [Authorize]
    public class FinanceCategoriesController : BaseController
    {
        private readonly IFinanceCategoryService _categoryService;
        private readonly ILogger _logger;

        public FinanceCategoriesController(ILoggerProvider loggerHelper, IFinanceCategoryService categoryService)
        {
            _categoryService = categoryService;
            _logger = loggerHelper.GetLogger<FinanceCategoriesController>();
        }

        [HttpGet]
        public Task<IActionResult> GetCategories(CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(GetCategories),
                null,
                HttpStatusCode.OK,
                AppMessage.FinanceCategoriesFetchSuccess,
                lp => _categoryService.GetCategoriesAsync(lp, cancellationToken));

        [HttpPost]
        public Task<IActionResult> CreateCategory([FromBody] FinanceCategoryCreateDto dto, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(CreateCategory),
                new { dto.Name, dto.Type },
                HttpStatusCode.Created,
                AppMessage.FinanceCategoryCreateSuccess,
                lp => _categoryService.CreateCategoryAsync(lp, dto, cancellationToken));

        [HttpDelete("{id}")]
        public Task<IActionResult> DeleteCategory(string id, CancellationToken cancellationToken)
            => ExecuteAsync(
                _logger,
                nameof(DeleteCategory),
                new { id },
                HttpStatusCode.OK,
                AppMessage.FinanceCategoryDeleteSuccess,
                lp => _categoryService.DeleteCategoryAsync(lp, id, cancellationToken),
                includeData: false);
    }
}
