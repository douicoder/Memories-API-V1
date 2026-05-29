using AutoMapper;
using WebApplication1.Domains;
using WebApplication1.DTOs.Letter;
using WebApplication1.DTOs.Memory;
using WebApplication1.DTOs.Question;

namespace WebApplication1.Infrastructure.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Letter mappings
        CreateMap<Letter, LetterResponseDto>();
        CreateMap<Letter, LetterListItemDto>();

        // Memory mappings
        CreateMap<Memory, MemoryResponseDto>();
        CreateMap<Memory, MemoryListItemDto>();
        CreateMap<Media, MemoryImageDto>();
        CreateMap<MemoryImage, MemoryImageDto>();

        // Question mappings
        CreateMap<Question, QuestionResponseDto>();
        CreateMap<Question, QuestionListItemDto>();
    }
}
