using AutoMapper;
using GrupoTecnofix_Api.Dtos.Especificacao;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.Mappings
{
    public class LotesInspecoesProfile : Profile
    {
        public LotesInspecoesProfile()
        {
            CreateMap<LoteInspecao, LoteInspecaoDto>()
                .ForMember(d => d.Minimo, o => o.MapFrom(s => DecimalTexto.Parse(s.Minimo)))
                .ForMember(d => d.Maximo, o => o.MapFrom(s => DecimalTexto.Parse(s.Maximo)))
                .ForMember(d => d.Aproximado, o => o.MapFrom(s => DecimalTexto.Parse(s.Aproximado)));
            CreateMap<LoteInspecaoDto, LoteInspecao>()
                .ForMember(d => d.Minimo, o => o.MapFrom(s => DecimalTexto.Format(s.Minimo)))
                .ForMember(d => d.Maximo, o => o.MapFrom(s => DecimalTexto.Format(s.Maximo)))
                .ForMember(d => d.Aproximado, o => o.MapFrom(s => DecimalTexto.Format(s.Aproximado)));
        }
    }
}
