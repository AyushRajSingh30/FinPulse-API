using AutoMapper;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Domain.Common;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Exceptions;

namespace FinPulse.Application.Services
{
    public class FinanceCategoryService : IFinanceCategoryService
    {
        private readonly IFinanceCategoryRepository _categoryRepository;
        private readonly IMapper _mapper;

        public FinanceCategoryService(IFinanceCategoryRepository categoryRepository, IMapper mapper)
        {
            _categoryRepository = categoryRepository;
            _mapper = mapper;
        }

        public async Task<List<FinanceCategoryResponseDto>> GetCategoriesAsync(
            LoggingProperties loggingProperties,
            CancellationToken cancellationToken = default)
        {
            var categories = await _categoryRepository.GetCategoriesAsync(loggingProperties, loggingProperties.UserID, cancellationToken);
            return _mapper.Map<List<FinanceCategoryResponseDto>>(categories);
        }

        public async Task<FinanceCategoryResponseDto> CreateCategoryAsync(
            LoggingProperties loggingProperties,
            FinanceCategoryCreateDto dto,
            CancellationToken cancellationToken = default)
        {
            var cat = _mapper.Map<FinanceCategory>(dto);
            cat.UserId = loggingProperties.UserID;
            cat.IsCustom = true;
            cat.CreatedBy = loggingProperties.UserID;
            cat.ModifiedBy = loggingProperties.UserID;
            cat.CreatedOn = DateTime.UtcNow;
            cat.ModifiedOn = DateTime.UtcNow;

            var created = await _categoryRepository.CreateCategoryAsync(loggingProperties, cat, cancellationToken);
            return _mapper.Map<FinanceCategoryResponseDto>(created);
        }

        public async Task<bool> DeleteCategoryAsync(
            LoggingProperties loggingProperties,
            string id,
            CancellationToken cancellationToken = default)
        {
            var deleted = await _categoryRepository.DeleteCategoryAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (!deleted)
            {
                throw AppException.NotFound(AppMessage.CustomCategoryNotFound);
            }
            return true;
        }
    }
}
