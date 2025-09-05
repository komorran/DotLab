using AutoMapper;
using DotLab.API.Models.Versions;
using Version = DotLab.Database.Models.Version;

namespace DotLab.API.Mappers;

public class VersionProfile: Profile
{
    public VersionProfile()
    {
        // Entity -> DTO
        CreateMap<Version, VersionResponseDto>();
        
        // DTO -> Entity (create)
        CreateMap<VersionCreateDto, Version>()
            .ForMember(d => d.Id, o => o.Ignore());

        // DTO -> Entity (update)
        CreateMap<VersionUpdateDto, Version>()
            .ForMember(d => d.Id, o => o.Ignore());
    }
}