using AutoMapper;
using GrupoTecnofix_Api.Dtos.ContaBancaria;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Mappings
{
    public class ContasBancariasProfile : Profile
    {
        public ContasBancariasProfile()
        {
            CreateMap<ContaBancariaCreateDto, ContaBancarium>();

            CreateMap<ContaBancariaUpdateDto, ContaBancarium>()
                .ForMember(d => d.IdContaBancaria, o => o.Ignore())
                .ForMember(d => d.ProximaSequenciaRemessa, o => o.Ignore());

            CreateMap<ContaBancarium, ContaBancariaListDto>();
            CreateMap<ContaBancarium, ContaBancariaUpdateDto>();
        }
    }
}
