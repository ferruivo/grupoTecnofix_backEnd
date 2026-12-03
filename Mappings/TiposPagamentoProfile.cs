using AutoMapper;
using GrupoTecnofix_Api.Dtos.TipoPagamento;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Mappings
{
    public class TiposPagamentoProfile : Profile
    {
        public TiposPagamentoProfile()
        {
            CreateMap<TipoPagamentoCreateDto, TipoPagamento>();

            CreateMap<TipoPagamentoUpdateDto, TipoPagamento>()
                .ForMember(d => d.IdTipoPagamento, o => o.Ignore());

            CreateMap<TipoPagamento, TipoPagamentoListDto>();
            CreateMap<TipoPagamento, TipoPagamentoUpdateDto>();
        }
    }
}
