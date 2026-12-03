using AutoMapper;
using GrupoTecnofix_Api.Dtos.PlanoConta;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Mappings
{
    public class PlanosContaProfile : Profile
    {
        public PlanosContaProfile()
        {
            CreateMap<PlanoContaCreateDto, PlanoContum>()
                .ForMember(d => d.Nivel, o => o.Ignore());

            CreateMap<PlanoContaUpdateDto, PlanoContum>()
                .ForMember(d => d.IdPlanoConta, o => o.Ignore())
                .ForMember(d => d.IdPai, o => o.Ignore())
                .ForMember(d => d.Nivel, o => o.Ignore())
                .ForMember(d => d.Natureza, o => o.Ignore());

            CreateMap<PlanoContum, PlanoContaListDto>();
            CreateMap<PlanoContum, PlanoContaUpdateDto>();
        }
    }
}
