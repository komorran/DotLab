using AutoMapper;
using DotLab.API.Models.Releases;
using DotLab.Database.Models.Releases;

namespace DotLab.API.Mappers;

public class ReleaseProfile : Profile
{
    public ReleaseProfile()
    {
        // Entity -> DTO
        CreateMap<Release, ReleaseResponseDto>();
        CreateMap<ReleaseTask, ReleaseTaskResponseDto>();

        // DTO -> Entity (create)
        CreateMap<ReleaseCreateDto, Release>()
            .ForMember(d => d.Created, 
                o => o.MapFrom(
                    date => DateTimeOffset.UtcNow))
            .ForMember(d => d.Status, 
                o => o.MapFrom(
                    date => ReleaseStatus.Planned))
            .ForMember(d => d.CurrentStep, 
                o => o.MapFrom(
                    date => ReleaseSteps.Init))
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.ReleaseThreadId, o => o.Ignore())
            .ForMember(d => d.MergeRequestId, o => o.Ignore());

        // DTO -> Entity (update)
        CreateMap<ReleaseUpdateDto, Release>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.Created, o => o.Ignore())
            .ForMember(d => d.Status, o => o.Ignore())
            .ForMember(d => d.CurrentStep, o => o.Ignore())
            .ForMember(d => d.ReleaseThreadId, o => o.Ignore())
            .ForMember(d => d.MergeRequestId, o => o.Ignore());
    }
}