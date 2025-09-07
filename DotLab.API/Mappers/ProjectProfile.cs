using AutoMapper;
using DotLab.API.Models.Projects;
using DotLab.Database.Models;

namespace DotLab.API.Mappers;

public class ProjectProfile : Profile
{
    public ProjectProfile()
    {
        // Entity -> DTO
        CreateMap<ProjectWorkflow, ProjectWorkflowResponseDto>();

        CreateMap<Project, ProjectResponseDto>();

        // DTO -> Entity (create)
        CreateMap<ProjectWorkflowCreateDto, ProjectWorkflow>();

        CreateMap<ProjectCreateDto, Project>()
            .ForMember(d => d.Id, o => o.Ignore());

        // DTO -> Entity (update)
        CreateMap<ProjectUpdateDto, Project>()
            .ForMember(d => d.Id, o => o.Ignore());
    }
}