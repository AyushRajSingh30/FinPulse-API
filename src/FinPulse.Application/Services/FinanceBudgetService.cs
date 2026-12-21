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
    public class FinanceBudgetService : IFinanceBudgetService
    {
        private readonly IFinanceBudgetRepository _budgetRepository;
        private readonly IFinanceTransactionRepository _transactionRepository;
        private readonly IMapper _mapper;

        public FinanceBudgetService(
            IFinanceBudgetRepository budgetRepository,
            IFinanceTransactionRepository transactionRepository,
            IMapper mapper)
        {
            _budgetRepository = budgetRepository;
            _transactionRepository = transactionRepository;
            _mapper = mapper;
        }

        public async Task<List<FinanceBudgetStatusDto>> GetBudgetsAsync(
            LoggingProperties loggingProperties,
            int? month,
            int? year,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            var targetMonth = month ?? now.Month;
            var targetYear = year ?? now.Year;

            if (targetMonth < 1 || targetMonth > 12)
            {
                throw AppException.BadRequest(AppMessage.MonthRangeInvalid);
            }

            var budgets = await _budgetRepository.GetBudgetsAsync(loggingProperties, loggingProperties.UserID, targetMonth, targetYear, cancellationToken);
            if (budgets.Count == 0)
            {
                return new List<FinanceBudgetStatusDto>();
            }

            var startOfMonth = new DateTime(targetYear, targetMonth, 1, 0, 0, 0, DateTimeKind.Utc);
            var endOfMonth = startOfMonth.AddMonths(1).AddSeconds(-1);

            var spentsByCategory = await _transactionRepository.GetCategorySpentsBatchAsync(
                loggingProperties,
                loggingProperties.UserID,
                budgets.Select(b => b.Category),
                startOfMonth,
                endOfMonth,
                cancellationToken);

            return budgets.Select(b =>
            {
                spentsByCategory.TryGetValue(b.Category, out var spent);
                return BuildBudgetStatusDto(b, spent);
            }).ToList();
        }

        public async Task<FinanceBudgetStatusDto> SetBudgetAsync(
            LoggingProperties loggingProperties,
            FinanceBudgetCreateDto dto,
            CancellationToken cancellationToken = default)
        {
            if (dto.MonthlyLimit <= 0)
            {
                throw AppException.BadRequest(AppMessage.AmountMustBePositive);
            }

            var budget = _mapper.Map<FinanceBudget>(dto);
            budget.UserId = loggingProperties.UserID;
            budget.CreatedBy = loggingProperties.UserID;
            budget.ModifiedBy = loggingProperties.UserID;

            var saved = await _budgetRepository.CreateOrUpdateBudgetAsync(loggingProperties, budget, cancellationToken);

            var now = DateTime.UtcNow;
            var targetMonth = saved.Month > 0 ? saved.Month : now.Month;
            var targetYear = saved.Year > 0 ? saved.Year : now.Year;
            var startOfMonth = new DateTime(targetYear, targetMonth, 1, 0, 0, 0, DateTimeKind.Utc);
            var endOfMonth = startOfMonth.AddMonths(1).AddSeconds(-1);

            var spent = await _transactionRepository.GetCategorySpentAsync(
                loggingProperties, loggingProperties.UserID, saved.Category, startOfMonth, endOfMonth, cancellationToken);

            return BuildBudgetStatusDto(saved, spent);
        }

        public async Task<bool> DeleteBudgetAsync(
            LoggingProperties loggingProperties,
            string id,
            CancellationToken cancellationToken = default)
        {
            var deleted = await _budgetRepository.DeleteBudgetAsync(loggingProperties, id, loggingProperties.UserID, cancellationToken);
            if (!deleted)
            {
                throw AppException.NotFound(string.Format(AppMessage.BudgetNotFoundFormat, id));
            }
            return true;
        }

        private static FinanceBudgetStatusDto BuildBudgetStatusDto(FinanceBudget budget, decimal spent)
        {
            var remaining = Math.Max(0, budget.MonthlyLimit - spent);
            var pct = budget.MonthlyLimit > 0 ? Math.Round((spent / budget.MonthlyLimit) * 100, 2) : 0;

            return new FinanceBudgetStatusDto
            {
                Id = budget.Id,
                Category = budget.Category,
                MonthlyLimit = budget.MonthlyLimit,
                CurrentSpent = spent,
                RemainingBudget = remaining,
                UtilizationPercentage = pct,
                IsExceeded = spent > budget.MonthlyLimit,
                Month = budget.Month,
                Year = budget.Year
            };
        }
    }
}
