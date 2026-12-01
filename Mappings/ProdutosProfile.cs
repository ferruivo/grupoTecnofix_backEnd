using AutoMapper;
using GrupoTecnofix_Api.Dtos.Fornecedor;
using GrupoTecnofix_Api.Dtos.Produto;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Mappings
{
    public class ProdutosProfile : Profile
    {
        public ProdutosProfile()
        {
            CreateMap<ProdutoDto, Produto>();
            CreateMap<Produto, ProdutoDto>();

            // FatorEmbalagem é tratado no ProdutosService (default 9999 / preserva valor atual)
            CreateMap<ProdutoCreateUpdate, Produto>()
                .ForMember(d => d.FatorEmbalagem, o => o.Ignore());
            CreateMap<Produto, ProdutoCreateUpdate>();
        }
    }
}
