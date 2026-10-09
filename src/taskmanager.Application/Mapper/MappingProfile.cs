using AutoMapper;
using taskmanager.Domain.Entities;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;

namespace taskmanager.Application.Mapper
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // User Mappings
            CreateMap<InviteUserDto, Users>();
            CreateMap<UserCreateDto, Users>();
            CreateMap<UserUpdateDto, Users>()
                .ForMember(dest => dest.Role, opt => opt.PreCondition(src => src.Role.HasValue && (int)src.Role.Value != 0))
                .ForMember(dest => dest.Status, opt => opt.PreCondition(src => src.Status.HasValue && (int)src.Status.Value != 0))
                .ForMember(dest => dest.TwoFactorEnabled, opt => opt.PreCondition(src => src.TwoFactorEnabled.HasValue))
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<Users, UserResponseDto>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => $"{src.FName} {src.LName}".Trim()));

            // Company Mappings
            CreateMap<CompanyCreateDto, Company>();

            // Task Mappings
            CreateMap<ChecklistItemDto, ChecklistItem>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => string.IsNullOrWhiteSpace(src.Id) ? Guid.NewGuid().ToString("N") : src.Id));
            CreateMap<ChecklistItem, ChecklistItemDto>();
            CreateMap<CreateTaskDto, TaskItem>()
                .ForMember(dest => dest.Color, opt => opt.MapFrom(src => string.IsNullOrWhiteSpace(src.Color) ? "#ffffff" : src.Color))
                .ForMember(dest => dest.Labels, opt => opt.MapFrom(src => src.Labels ?? new List<string>()))
                .ForMember(dest => dest.Checklist, opt => opt.MapFrom(src => src.Checklist ?? new List<ChecklistItemDto>()));
            CreateMap<UpdateTaskDto, TaskItem>()
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<TaskItem, TaskResponseDto>()
                .ForMember(dest => dest.UserId, opt => opt.MapFrom(src => src.CreatedBy))
                .ForMember(dest => dest.Labels, opt => opt.MapFrom(src => (src.Labels ?? new List<string>()).Select(id => new TaskLabelDto { Id = id }).ToList()));
            CreateMap<TaskResponseDto, TaskItem>()
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.UserId))
                .ForMember(dest => dest.Labels, opt => opt.MapFrom(src => (src.Labels ?? new List<TaskLabelDto>()).Select(l => l.Id).ToList()))
                .ForMember(dest => dest.Checklist, opt => opt.MapFrom(src => src.Checklist ?? new List<ChecklistItemDto>()));

            // Timeline Mappings
            CreateMap<FieldChangeDto, FieldChange>();
            CreateMap<FieldChange, FieldChangeDto>();
            CreateMap<CreateTimelineEventDto, TimelineEvent>()
                .ForMember(dest => dest.Changes, opt => opt.MapFrom(src => src.Changes ?? new List<FieldChangeDto>()))
                .ForMember(dest => dest.Metadata, opt => opt.MapFrom(src => src.Metadata ?? new Dictionary<string, string>()));
            CreateMap<TimelineEvent, TimelineResponseDto>()
                .ForMember(dest => dest.PerformedByUserId, opt => opt.MapFrom(src => src.CreatedBy));

            // Label Mappings
            CreateMap<CreateLabelDto, LabelItem>();
            CreateMap<UpdateLabelDto, LabelItem>()
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<LabelItem, LabelResponseDto>();

            // Notepad Mappings
            CreateMap<NotepadNote, NotepadNoteDto>();
            CreateMap<CreateNotepadNoteDto, NotepadNote>();

            // Finance Mappings
            CreateMap<FinanceTransactionCreateDto, FinanceTransaction>();
            CreateMap<FinanceTransactionUpdateDto, FinanceTransaction>();
            CreateMap<FinanceTransaction, FinanceTransactionResponseDto>()
                .ForMember(dest => dest.TransactionTypeName, opt => opt.MapFrom(src => src.TransactionType.ToString()))
                .ForMember(dest => dest.PaymentMethodName, opt => opt.MapFrom(src => src.PaymentMethod.ToString()));

            CreateMap<CreditCardCreateDto, CreditCard>();
            CreateMap<CreditCardUpdateDto, CreditCard>()
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<CreditCard, CreditCardResponseDto>();

            CreateMap<FinanceCategoryCreateDto, FinanceCategory>()
                .ForMember(dest => dest.SubCategories, opt => opt.MapFrom(src => src.SubCategories ?? new List<string>()));
            CreateMap<FinanceCategory, FinanceCategoryResponseDto>();

            CreateMap<FinanceBudgetCreateDto, FinanceBudget>();
            CreateMap<RecurringTransactionCreateDto, RecurringTransaction>();
            CreateMap<RecurringTransaction, RecurringTransactionResponseDto>();
        }
    }
}
