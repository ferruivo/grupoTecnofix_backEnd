using AutoMapper;
using GrupoTecnofix_Api.Dtos.NaoConformidade;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Mappings
{
    public class NaoConformidadeProfile : Profile
    {
        public NaoConformidadeProfile()
        {
            // Acoes sao sincronizadas manualmente no service; auditoria e preenchida la tambem.
            CreateMap<NaoConformidadeSaveDto, NaoConformidade>()
                .ForMember(d => d.IdNaoConformidade, o => o.Ignore())
                .ForMember(d => d.Acoes, o => o.Ignore())
                .ForMember(d => d.DataCadastro, o => o.Ignore())
                .ForMember(d => d.IdUsuarioCadastro, o => o.Ignore())
                .ForMember(d => d.DataAlteracao, o => o.Ignore())
                .ForMember(d => d.IdUsuarioAlteracao, o => o.Ignore());
            CreateMap<NaoConformidadeCreateDto, NaoConformidade>().IncludeBase<NaoConformidadeSaveDto, NaoConformidade>();
            CreateMap<NaoConformidadeUpdateDto, NaoConformidade>().IncludeBase<NaoConformidadeSaveDto, NaoConformidade>();

            CreateMap<NaoConformidadeAcao, NaoConformidadeAcaoDto>()
                .ForMember(d => d.IdAcao, o => o.MapFrom(s => (int?)s.IdAcao));
        }
    }
}
