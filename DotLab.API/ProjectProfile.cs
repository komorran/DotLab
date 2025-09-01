using AutoMapper;
using DotLab.API.Models;
using DotLab.Database.Models;

namespace DotLab.API;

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
    }
}