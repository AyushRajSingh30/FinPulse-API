using System.Diagnostics;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Logging;
using FinPulse.Domain.Common;
using FinPulse.Domain.Entities;
using FinPulse.Domain.Enums;
using FinPulse.Domain.Exceptions;

namespace FinPulse.Application.Services
{
    using ILogger = Serilog.ILogger;

    public class WealthService : IWealthService
    {
        private readonly IInvestmentRepository _investmentRepository;
        private readonly IInvestmentTransactionRepository _investmentTxRepository;
        private readonly IFinancialGoalRepository _goalRepository;
        private readonly IGoalCategoryRepository _goalCategoryRepository;
        private readonly IInvestmentCalculationService _investmentCalc;
        private readonly IGoalCalculationService _goalCalc;
        private readonly ILogger? _logger;

        public WealthService(
            IInvestmentRepository investmentRepository,
            IInvestmentTransactionRepository investmentTxRepository,
            IFinancialGoalRepository goalRepository,
            IGoalCategoryRepository goalCategoryRepository,
            IInvestmentCalculationService investmentCalc,
            IGoalCalculationService goalCalc,
            ILoggerProvider? loggerProvider = null)
        {
            _investmentRepository = investmentRepository;
            _investmentTxRepository = investmentTxRepository;
            _goalRepository = goalRepository;
            _goalCategoryRepository = goalCategoryRepository;
            _investmentCalc = investmentCalc;
            _goalCalc = goalCalc;
            _logger = loggerProvider?.GetLogger<WealthService>();
        }

        public async Task<WealthDashboardDto> GetWealthDashboardAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetWealthDashboardAsync), watch.ElapsedMilliseconds);
                var userId = EnsureUserId(loggingProperties);
                var invTask = _investmentRepository.GetInvestmentsByUserIdAsync(loggingProperties, userId, cancellationToken);
                var txTask = _investmentTxRepository.GetAllByUserIdAsync(loggingProperties, userId, cancellationToken);
                var goalTask = _goalRepository.GetGoalsByUserIdAsync(loggingProperties, userId, cancellationToken);
                await Task.WhenAll(invTask, txTask, goalTask);

                var txByInv = txTask.Result.GroupBy(t => t.InvestmentId).ToDictionary(g => g.Key, g => (IReadOnlyCollection<InvestmentTransaction>)g.ToList());
                var goalMap = goalTask.Result.ToDictionary(g => g.Id, g => g.GoalName);
                var enrichedInvestments = invTask.Result
                    .Select(i => _investmentCalc.EnrichInvestment(
                        i,
                        !string.IsNullOrWhiteSpace(i.LinkedGoalId) && goalMap.TryGetValue(i.LinkedGoalId, out var gName) ? gName : null,
                        txByInv.TryGetValue(i.Id, out var list) ? list : null))
                    .ToList();

                var investmentsByGoal = enrichedInvestments
                    .Where(i => !string.IsNullOrWhiteSpace(i.LinkedGoalId))
                    .GroupBy(i => i.LinkedGoalId!)
                    .ToDictionary(g => g.Key, g => g.ToList());

                var goalDtos = goalTask.Result
                    .Select(g => _goalCalc.CalculateGoalProgress(
                        g,
                        investmentsByGoal.TryGetValue(g.Id, out var linked) ? linked : new List<InvestmentResponseDto>()))
                    .ToList();

                var active = enrichedInvestments.Where(i => i.Status != InvestmentStatus.Closed).ToList();
                var totalInvested = active.Sum(i => i.TotalInvested);
                var currentPortfolio = active.Sum(i => i.CurrentValue);
                var verifiedAssets = active.Where(i => i.IsVerifiedBalance).Sum(i => i.CurrentValue);
                var estimatedAssets = active.Where(i => !i.IsVerifiedBalance).Sum(i => i.CurrentValue);
                var expectedMaturity = active.Sum(i => i.ProjectedMaturityValue);
                var expectedReturns = expectedMaturity - totalInvested;
                var growthPct = totalInvested > 0m
                    ? decimal.Round(((currentPortfolio - totalInvested) / totalInvested) * 100m, 2, MidpointRounding.AwayFromZero)
                    : 0m;

                var allocation = active
                    .GroupBy(i => i.AssetTypeName)
                    .Select(g =>
                    {
                        var val = g.Sum(x => x.CurrentValue);
                        return new AssetAllocationItem
                        {
                            AssetType = g.Key,
                            Invested = g.Sum(x => x.TotalInvested),
                            CurrentValue = val,
                            Percentage = currentPortfolio > 0m ? decimal.Round((val / currentPortfolio) * 100m, 2, MidpointRounding.AwayFromZero) : 0m
                        };
                    })
                    .OrderByDescending(a => a.CurrentValue)
                    .ToList();

                return new WealthDashboardDto
                {
                    TotalInvested = totalInvested,
                    CurrentPortfolioValue = currentPortfolio,
                    VerifiedAssetsValue = verifiedAssets,
                    EstimatedAssetsValue = estimatedAssets,
                    ActiveInvestmentsCount = enrichedInvestments.Count(i => i.Status == InvestmentStatus.Active),
                    ExpectedMaturityValue = expectedMaturity,
                    ExpectedReturns = expectedReturns,
                    OverallGrowthPercentage = growthPct,
                    Investments = enrichedInvestments,
                    Goals = goalDtos,
                    AssetAllocation = allocation
                };
            }
            catch (Exception ex)
            {
                _logger?.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetWealthDashboardAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger?.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetWealthDashboardAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<InvestmentResponseDto> CreateInvestmentAsync(LoggingProperties loggingProperties, InvestmentCreateDto dto, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            string? linkedGoalName = null;
            if (!string.IsNullOrWhiteSpace(dto.LinkedGoalId))
            {
                var goal = await _goalRepository.GetGoalByIdAsync(loggingProperties, dto.LinkedGoalId, userId, cancellationToken)
                    ?? throw AppException.NotFound(string.Format(AppMessage.GoalNotFoundFormat, dto.LinkedGoalId));
                linkedGoalName = goal.GoalName;
            }

            var existing = await _investmentRepository.GetInvestmentsByUserIdAsync(loggingProperties, userId, cancellationToken);
            var code = $"INV-{(existing.Count + 1):D3}";

            var invDate = dto.InvestmentDate ?? DateTime.UtcNow;
            var hasTenure = (dto.TenureMonths ?? 0) > 0 || (dto.TenureDays ?? 0) > 0;
            var inv = new Investment
            {
                UserId = userId,
                InvestmentCode = code,
                InvestmentName = dto.InvestmentName.Trim(),
                Institution = dto.Institution.Trim(),
                AssetType = dto.AssetType,
                LinkedGoalId = string.IsNullOrWhiteSpace(dto.LinkedGoalId) ? null : dto.LinkedGoalId.Trim(),
                InvestmentDate = invDate,
                PrincipalAmount = decimal.Round(dto.PrincipalAmount, 2, MidpointRounding.AwayFromZero),
                MonthlyContribution = dto.MonthlyContribution,
                InterestRate = dto.InterestRate,
                TenureMonths = dto.TenureMonths,
                TenureDays = dto.TenureDays,
                MaturityDate = dto.MaturityDate ?? (hasTenure ? invDate.AddMonths(dto.TenureMonths ?? 0).AddDays(dto.TenureDays ?? 0) : null),
                CurrentValue = decimal.Round(dto.CurrentValue ?? dto.PrincipalAmount, 2, MidpointRounding.AwayFromZero),
                IsVerifiedBalance = dto.IsVerifiedBalance,
                AutoRecordMonthly = dto.AutoRecordMonthly,
                ExternalSymbol = string.IsNullOrWhiteSpace(dto.ExternalSymbol) ? null : dto.ExternalSymbol.Trim(),
                Status = InvestmentStatus.Active,
                Notes = dto.Notes,
                CreatedBy = userId,
                ModifiedBy = userId,
                CreatedOn = DateTime.UtcNow,
                ModifiedOn = DateTime.UtcNow
            };

            var created = await _investmentRepository.CreateInvestmentAsync(loggingProperties, inv, cancellationToken);
            return _investmentCalc.EnrichInvestment(created, linkedGoalName);
        }

        public async Task<InvestmentResponseDto> UpdateInvestmentAsync(LoggingProperties loggingProperties, string id, InvestmentUpdateDto dto, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var inv = await _investmentRepository.GetInvestmentByIdAsync(loggingProperties, id, userId, cancellationToken)
                ?? throw AppException.NotFound(string.Format(AppMessage.InvestmentNotFoundFormat, id));

            var normalizedGoalId = string.IsNullOrWhiteSpace(dto.LinkedGoalId) ? null : dto.LinkedGoalId.Trim();
            string? linkedGoalName = null;
            if (!string.IsNullOrWhiteSpace(normalizedGoalId))
            {
                var goal = await _goalRepository.GetGoalByIdAsync(loggingProperties, normalizedGoalId, userId, cancellationToken)
                    ?? throw AppException.NotFound(string.Format(AppMessage.GoalNotFoundFormat, normalizedGoalId));
                linkedGoalName = goal.GoalName;
            }

            inv.InvestmentName = dto.InvestmentName.Trim();
            inv.Institution = dto.Institution.Trim();
            inv.LinkedGoalId = normalizedGoalId;
            inv.InterestRate = dto.InterestRate;
            inv.TenureMonths = dto.TenureMonths;
            inv.TenureDays = dto.TenureDays;
            inv.MaturityDate = dto.MaturityDate;
            inv.CurrentValue = decimal.Round(dto.CurrentValue, 2, MidpointRounding.AwayFromZero);
            inv.IsVerifiedBalance = dto.IsVerifiedBalance;
            inv.AutoRecordMonthly = dto.AutoRecordMonthly;
            inv.ExternalSymbol = string.IsNullOrWhiteSpace(dto.ExternalSymbol) ? null : dto.ExternalSymbol.Trim();
            inv.Status = dto.Status;
            inv.Notes = dto.Notes;
            inv.ModifiedBy = userId;
            inv.ModifiedOn = DateTime.UtcNow;

            await _investmentRepository.UpdateInvestmentAsync(loggingProperties, inv, cancellationToken);
            return _investmentCalc.EnrichInvestment(inv, linkedGoalName);
        }

        public async Task<bool> DeleteInvestmentAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var deleted = await _investmentRepository.DeleteInvestmentAsync(loggingProperties, id, userId, cancellationToken);
            if (!deleted) throw AppException.NotFound(string.Format(AppMessage.InvestmentNotFoundFormat, id));
            return true;
        }

        public async Task<FinancialGoalResponseDto> CreateGoalAsync(LoggingProperties loggingProperties, FinancialGoalCreateDto dto, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var existing = await _goalRepository.GetGoalsByUserIdAsync(loggingProperties, userId, cancellationToken);

            var goal = new FinancialGoal
            {
                UserId = userId,
                GoalCode = $"GOAL-{(existing.Count + 1):D3}",
                GoalName = dto.GoalName.Trim(),
                Category = dto.Category.Trim(),
                TargetAmount = decimal.Round(dto.TargetAmount, 2, MidpointRounding.AwayFromZero),
                ExpectedInflationPercent = dto.ExpectedInflationPercent,
                TargetDate = dto.TargetDate,
                Notes = dto.Notes,
                CreatedBy = userId,
                ModifiedBy = userId,
                CreatedOn = DateTime.UtcNow,
                ModifiedOn = DateTime.UtcNow
            };

            var created = await _goalRepository.CreateGoalAsync(loggingProperties, goal, cancellationToken);
            return _goalCalc.CalculateGoalProgress(created, Array.Empty<InvestmentResponseDto>());
        }

        public async Task<FinancialGoalResponseDto> UpdateGoalAsync(LoggingProperties loggingProperties, string id, FinancialGoalUpdateDto dto, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var goal = await _goalRepository.GetGoalByIdAsync(loggingProperties, id, userId, cancellationToken)
                ?? throw AppException.NotFound(string.Format(AppMessage.GoalNotFoundFormat, id));

            goal.GoalName = dto.GoalName.Trim();
            goal.Category = dto.Category.Trim();
            goal.TargetAmount = decimal.Round(dto.TargetAmount, 2, MidpointRounding.AwayFromZero);
            goal.ExpectedInflationPercent = dto.ExpectedInflationPercent;
            goal.TargetDate = dto.TargetDate;
            goal.Notes = dto.Notes;
            goal.ModifiedBy = userId;
            goal.ModifiedOn = DateTime.UtcNow;

            await _goalRepository.UpdateGoalAsync(loggingProperties, goal, cancellationToken);

            var investments = await _investmentRepository.GetInvestmentsByUserIdAsync(loggingProperties, userId, cancellationToken);
            var linked = investments.Where(i => i.LinkedGoalId == id).Select(i => _investmentCalc.EnrichInvestment(i, goal.GoalName)).ToList();
            return _goalCalc.CalculateGoalProgress(goal, linked);
        }

        public async Task<FinancialGoalResponseDto> CloseGoalAsync(LoggingProperties loggingProperties, string id, FinancialGoalCloseDto dto, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var goalTask = _goalRepository.GetGoalByIdAsync(loggingProperties, id, userId, cancellationToken);
            var invTask = _investmentRepository.GetInvestmentsByUserIdAsync(loggingProperties, userId, cancellationToken);
            var txTask = _investmentTxRepository.GetAllByUserIdAsync(loggingProperties, userId, cancellationToken);
            await Task.WhenAll(goalTask, invTask, txTask);

            var goal = goalTask.Result
                ?? throw AppException.NotFound(string.Format(AppMessage.GoalNotFoundFormat, id));

            var txByInv = txTask.Result
                .GroupBy(t => t.InvestmentId)
                .ToDictionary(g => g.Key, g => (IReadOnlyCollection<InvestmentTransaction>)g.ToList());

            var linkedRaw = invTask.Result.Where(i => i.LinkedGoalId == id).ToList();
            var updateTasks = new List<Task>();
            if (dto.CloseLinkedInvestments)
            {
                foreach (var inv in linkedRaw.Where(i => i.Status != InvestmentStatus.Closed))
                {
                    inv.Status = InvestmentStatus.Closed;
                    inv.ModifiedBy = userId;
                    inv.ModifiedOn = DateTime.UtcNow;
                    updateTasks.Add(_investmentRepository.UpdateInvestmentAsync(loggingProperties, inv, cancellationToken));
                }
            }

            var enrichedLinked = linkedRaw
                .Select(i => _investmentCalc.EnrichInvestment(
                    i,
                    goal.GoalName,
                    txByInv.TryGetValue(i.Id, out var list) ? list : null))
                .ToList();

            goal.IsClosed = true;
            goal.ClosedOn = DateTime.UtcNow;
            goal.AchievedAmount = enrichedLinked.Sum(i => i.CurrentValue);
            goal.ModifiedBy = userId;
            goal.ModifiedOn = DateTime.UtcNow;

            updateTasks.Add(_goalRepository.UpdateGoalAsync(loggingProperties, goal, cancellationToken));
            await Task.WhenAll(updateTasks);
            return _goalCalc.CalculateGoalProgress(goal, enrichedLinked);
        }

        public async Task<bool> DeleteGoalAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var deleted = await _goalRepository.DeleteGoalAsync(loggingProperties, id, userId, cancellationToken);
            if (!deleted) throw AppException.NotFound(string.Format(AppMessage.GoalNotFoundFormat, id));

            // Unlink investments in parallel so mistaken-goal deletion keeps real money active in Total Wealth
            var investments = await _investmentRepository.GetInvestmentsByUserIdAsync(loggingProperties, userId, cancellationToken);
            var unlinkTasks = investments
                .Where(i => i.LinkedGoalId == id)
                .Select(inv =>
                {
                    inv.LinkedGoalId = null;
                    inv.ModifiedBy = userId;
                    inv.ModifiedOn = DateTime.UtcNow;
                    return _investmentRepository.UpdateInvestmentAsync(loggingProperties, inv, cancellationToken);
                });
            await Task.WhenAll(unlinkTasks);

            return true;
        }

        public async Task<List<GoalCategoryResponseDto>> GetGoalCategoriesAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var items = await _goalCategoryRepository.GetGoalCategoriesAsync(loggingProperties, userId, cancellationToken);
            return items.Select(c => new GoalCategoryResponseDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                IsCustom = c.IsCustom
            }).ToList();
        }

        public async Task<GoalCategoryResponseDto> CreateGoalCategoryAsync(LoggingProperties loggingProperties, GoalCategoryCreateDto dto, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var cleanName = dto.Name.Trim();
            if (string.IsNullOrWhiteSpace(cleanName))
                throw AppException.BadRequest(AppMessage.GoalCategoryNameRequired);

            var existing = await _goalCategoryRepository.GetGoalCategoriesAsync(loggingProperties, userId, cancellationToken);
            if (existing.Any(c => string.Equals(c.Name, cleanName, StringComparison.OrdinalIgnoreCase)))
                throw AppException.BadRequest(string.Format(AppMessage.GoalCategoryAlreadyExistsFormat, cleanName));

            var created = await _goalCategoryRepository.CreateGoalCategoryAsync(loggingProperties, new GoalCategoryItem
            {
                UserId = userId,
                Name = cleanName,
                Description = dto.Description?.Trim(),
                IsCustom = true,
                CreatedBy = userId,
                ModifiedBy = userId,
                CreatedOn = DateTime.UtcNow,
                ModifiedOn = DateTime.UtcNow
            }, cancellationToken);

            return new GoalCategoryResponseDto
            {
                Id = created.Id,
                Name = created.Name,
                Description = created.Description,
                IsCustom = created.IsCustom
            };
        }

        public async Task<bool> DeleteGoalCategoryAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var deleted = await _goalCategoryRepository.DeleteGoalCategoryAsync(loggingProperties, id, userId, cancellationToken);
            if (!deleted) throw AppException.NotFound(AppMessage.CustomGoalCategoryNotFound);
            return true;
        }

        public async Task<List<InvestmentTransactionResponseDto>> GetInvestmentTransactionsAsync(LoggingProperties loggingProperties, string investmentId, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            var items = await _investmentTxRepository.GetByInvestmentIdAsync(loggingProperties, investmentId, userId, cancellationToken);
            return items.Select(t => new InvestmentTransactionResponseDto
            {
                Id = t.Id,
                InvestmentId = t.InvestmentId,
                TransactionDate = t.TransactionDate,
                TransactionType = t.TransactionType,
                Amount = t.Amount,
                Units = t.Units,
                Notes = t.Notes
            }).ToList();
        }

        public async Task<InvestmentTransactionResponseDto> RecordInvestmentTransactionAsync(LoggingProperties loggingProperties, InvestmentTransactionCreateDto dto, CancellationToken cancellationToken = default)
        {
            var userId = EnsureUserId(loggingProperties);
            if (dto.Amount <= 0m) throw AppException.BadRequest(AppMessage.AmountMustBePositive);

            var inv = await _investmentRepository.GetInvestmentByIdAsync(loggingProperties, dto.InvestmentId, userId, cancellationToken)
                ?? throw AppException.NotFound(string.Format(AppMessage.InvestmentNotFoundFormat, dto.InvestmentId));

            var tx = await _investmentTxRepository.CreateAsync(loggingProperties, new InvestmentTransaction
            {
                UserId = userId,
                InvestmentId = inv.Id,
                TransactionDate = dto.TransactionDate ?? DateTime.UtcNow,
                TransactionType = dto.TransactionType,
                Amount = decimal.Round(dto.Amount, 2, MidpointRounding.AwayFromZero),
                Units = dto.Units,
                Notes = dto.Notes,
                CreatedBy = userId,
                ModifiedBy = userId,
                CreatedOn = DateTime.UtcNow,
                ModifiedOn = DateTime.UtcNow
            }, cancellationToken);

            if (inv.AssetType != AssetType.RecurringDeposit)
            {
                if (dto.TransactionType is InvestmentTransactionType.Buy or InvestmentTransactionType.SIP)
                {
                    inv.PrincipalAmount += tx.Amount;
                    inv.CurrentValue += tx.Amount;
                }
                else if (dto.TransactionType == InvestmentTransactionType.Redemption)
                {
                    inv.CurrentValue = Math.Max(0m, inv.CurrentValue - tx.Amount);
                }
            }
            inv.ModifiedBy = userId;
            inv.ModifiedOn = DateTime.UtcNow;
            await _investmentRepository.UpdateInvestmentAsync(loggingProperties, inv, cancellationToken);

            return new InvestmentTransactionResponseDto
            {
                Id = tx.Id,
                InvestmentId = tx.InvestmentId,
                TransactionDate = tx.TransactionDate,
                TransactionType = tx.TransactionType,
                Amount = tx.Amount,
                Units = tx.Units,
                Notes = tx.Notes
            };
        }

        private static string EnsureUserId(LoggingProperties loggingProperties)
        {
            if (string.IsNullOrWhiteSpace(loggingProperties.UserID))
                throw AppException.Unauthorized(AppMessage.UserIdentityRequired);
            return loggingProperties.UserID;
        }
    }
}
