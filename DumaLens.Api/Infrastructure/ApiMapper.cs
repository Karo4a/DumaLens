using AutoMapper;
using DumaLens.Api.Models.Auth;
using DumaLens.Api.Models.Bills;
using DumaLens.Api.Models.Classifiers;
using DumaLens.Api.Models.Convocations;
using DumaLens.Api.Models.Deputies;
using DumaLens.Api.Models.Factions;
using DumaLens.Api.Models.Me;
using DumaLens.Api.Models.Stats;
using DumaLens.Api.Models.Tags;
using DumaLens.Api.Models.Users;
using DumaLens.Api.Models.Votes;
using DumaLens.Services.Contracts.Models;

namespace DumaLens.Api.Infrastructure;

/// <summary>
/// Профиль автомаппинга API
/// </summary>
public class ApiMapper : Profile
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public ApiMapper()
    {
        CreateMap<SearchVotesRequestApiModel, VoteSearchQueryModel>()
            .ForMember(destination => destination.Query, option => option.MapFrom(source => source.Q))
            .ForMember(destination => destination.HasResults, option => option.Ignore());
        CreateMap<FactionConditionRequestApiModel, FactionConditionQueryModel>();
        CreateMap<VoteSearchResultModel, VoteSearchResultApiModel>();
        CreateMap<VoteBranchSummaryModel, VoteBranchSummaryApiModel>();
        CreateMap<VoteSearchItemModel, VoteApiModel>()
            .ForMember(destination => destination.Id, option => option.MapFrom(source => source.SiteId));
        CreateMap<VoteFactionStatsItemModel, VoteFactionStatsApiModel>();
        CreateMap<VoteDetailsModel, VoteDetailsApiModel>()
            .IncludeBase<VoteSearchItemModel, VoteApiModel>();
        CreateMap<DeputyVoteGroupModel, DeputyVoteGroupApiModel>();
        CreateMap<DeputyVoteItemModel, DeputyVoteApiModel>()
            .ForMember(destination => destination.Id, option => option.MapFrom(source => source.DeputySiteId));
        CreateMap<BillCardModel, BillApiModel>();
        CreateMap<BillClassificationModel, BillClassificationApiModel>();
        CreateMap<BillLegalBranchModel, BillLegalBranchApiModel>();
        CreateMap<BillThematicBlockModel, BillThematicBlockApiModel>();
        CreateMap<BillVoteModel, BillVoteApiModel>()
            .ForMember(destination => destination.Id, option => option.MapFrom(source => source.SiteId));
        CreateMap<BillFactionPositionModel, BillFactionPositionApiModel>();
        CreateMap<BillSearchItemModel, BillSearchItemApiModel>();
        CreateMap<ImportanceModel, ImportanceApiModel>();
        CreateMap<SetImportanceRequestApiModel, SetImportanceModel>();
        CreateMap<FactionCardModel, FactionApiModel>();
        CreateMap<FactionPeriodModel, FactionPeriodApiModel>()
            .ForMember(destination => destination.Convocation, option => option.MapFrom(source => source.ConvocationNumber));
        CreateMap<FactionConvocationStatsModel, FactionConvocationStatsApiModel>()
            .ForMember(destination => destination.Convocation, option => option.MapFrom(source => source.ConvocationNumber));
        CreateMap<DeputyCardModel, DeputyApiModel>()
            .ForMember(destination => destination.Id, option => option.MapFrom(source => source.SiteId));
        CreateMap<DeputyMembershipModel, DeputyMembershipApiModel>()
            .ForMember(destination => destination.Convocation, option => option.MapFrom(source => source.ConvocationNumber));
        CreateMap<DeputyListItemModel, DeputyListItemApiModel>()
            .ForMember(destination => destination.Id, option => option.MapFrom(source => source.SiteId));
        CreateMap<ConvocationCatalogItemModel, ConvocationApiModel>();
        CreateMap<StatsOverviewModel, StatsOverviewApiModel>();
        // Auth (Э9)
        CreateMap<LoginRequestApiModel, LoginModel>();
        CreateMap<RefreshRequestApiModel, RefreshRequestModel>();
        CreateMap<ChangePasswordRequestApiModel, ChangePasswordModel>();
        CreateMap<AuthResultModel, AuthResponseApiModel>();
        CreateMap<UserProfileModel, UserProfileApiModel>();
        CreateMap<CreateUserRequestApiModel, CreateUserModel>();
        CreateMap<UpdateUserRequestApiModel, UpdateUserModel>();
        CreateMap<UserListItemModel, UserApiModel>();
        CreateMap<UserPageModel, UserPageApiModel>();
        CreateMap<ResetPasswordResultModel, ResetPasswordResponseApiModel>();
        // Справочники официальных признаков (Э11.0)
        CreateMap<ClassifierCatalogModel, ClassifierCatalogApiModel>();
        CreateMap<ClassifierSectionModel, ClassifierSectionApiModel>();
        CreateMap<ThematicBlockModel, ThematicBlockApiModel>();
        // Редакционные теги (Э11.1)
        CreateMap<TagModel, TagApiModel>();
        CreateMap<TagQueueItemModel, TagQueueItemApiModel>();
        CreateMap<TagModerationPageModel, TagModerationPageApiModel>();
        CreateMap<CreateTagRequestApiModel, CreateTagModel>();
        CreateMap<UpdateTagRequestApiModel, UpdateTagModel>();
        CreateMap<MergeTagRequestApiModel, TagMergeModel>();
        CreateMap<ArchiveTagRequestApiModel, TagArchiveModel>();
        CreateMap<RestoreTagRequestApiModel, TagRestoreModel>();
        CreateMap<TagBindingDecisionRequestApiModel, TagBindingDecisionModel>();
        CreateMap<ManualTagRequestApiModel, ManualTagModel>();
        CreateMap<TagRuleModel, TagRuleApiModel>();
        CreateMap<CreateTagRuleRequestApiModel, CreateTagRuleModel>();
        CreateMap<UpdateTagRuleRequestApiModel, UpdateTagRuleModel>();
        CreateMap<ApplyTagRulesRequestApiModel, ApplyTagRulesModel>();
        CreateMap<TagRuleApplyResultModel, TagRuleApplyResultApiModel>();
        CreateMap<TagRuleApplyItemModel, TagRuleApplyItemApiModel>();
        CreateMap<AuditItemModel, AuditItemApiModel>();
        CreateMap<AuditPageModel, AuditPageApiModel>();
        CreateMap<QualityPageModel, QualityPageApiModel>();
        CreateMap<QualityVoteModel, QualityVoteApiModel>();
        CreateMap<QuarantineItemModel, QuarantineItemApiModel>();
        CreateMap<CorrectionModel, CorrectionApiModel>();
        CreateMap<ApplyCorrectionRequestApiModel, ApplyCorrectionModel>();
        // Рабочее место исследователя (Э12)
        CreateMap<SavedQueryModel, SavedQueryApiModel>();
        CreateMap<CreateSavedQueryRequestApiModel, CreateSavedQueryModel>();
        CreateMap<UpdateSavedQueryRequestApiModel, UpdateSavedQueryModel>();
        CreateMap<CollectionModel, CollectionApiModel>();
        CreateMap<CollectionItemModel, CollectionItemApiModel>();
        CreateMap<CreateCollectionRequestApiModel, CreateCollectionModel>();
        CreateMap<UpdateCollectionRequestApiModel, UpdateCollectionModel>();
        CreateMap<AddCollectionItemRequestApiModel, AddCollectionItemModel>();
    }
}