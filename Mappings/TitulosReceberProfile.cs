using AutoMapper;
using GrupoTecnofix_Api.Dtos.TituloReceber;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Mappings
{
    public class TitulosReceberProfile : Profile
    {
        public TitulosReceberProfile()
        {
            CreateMap<TituloReceberCreateDto, TituloReceber>()
                .ForMember(d => d.IdTituloReceber, o => o.Ignore())
                .ForMember(d => d.ValorTotal, o => o.Ignore())
                .ForMember(d => d.Status, o => o.Ignore())
                .ForMember(d => d.ParcelaRecebers, o => o.Ignore());
        }
    }
}
