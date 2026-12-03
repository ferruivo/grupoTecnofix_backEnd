using AutoMapper;
using GrupoTecnofix_Api.Dtos.TituloPagar;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Mappings
{
    public class TitulosPagarProfile : Profile
    {
        public TitulosPagarProfile()
        {
            CreateMap<TituloPagarCreateDto, TituloPagar>()
                .ForMember(d => d.IdTituloPagar, o => o.Ignore())
                .ForMember(d => d.Status, o => o.Ignore())
                .ForMember(d => d.IdPedidoCompra, o => o.Ignore())
                .ForMember(d => d.IdNotaFiscalEntrada, o => o.Ignore())
                .ForMember(d => d.ParcelaPagars, o => o.Ignore())
                .ForMember(d => d.IdPlanoContaNavigation, o => o.Ignore())
                .ForMember(d => d.IdTipoPagamentoNavigation, o => o.Ignore());
        }
    }
}
