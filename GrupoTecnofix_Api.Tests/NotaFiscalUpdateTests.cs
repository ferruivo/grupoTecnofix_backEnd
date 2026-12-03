using System.Reflection;
using AutoMapper;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.NotaFiscal;
using GrupoTecnofix_Api.Mappings;
using GrupoTecnofix_Api.Models;
using Xunit;

namespace GrupoTecnofix_Api.Tests
{
    public class NotaFiscalUpdateTests
    {
        public class RepoStub : DispatchProxy
        {
            public List<NotaFiscalItem> ItensRemovidos { get; } = new();
            public List<NotaFiscalItemTributo> TributosRemovidos { get; } = new();

            protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            {
                if (targetMethod?.Name == nameof(INotaFiscalRepository.RemoverItens))
                    ItensRemovidos.AddRange((IEnumerable<NotaFiscalItem>)args![0]!);
                else if (targetMethod?.Name == nameof(INotaFiscalRepository.RemoverTributos))
                    TributosRemovidos.AddRange((IEnumerable<NotaFiscalItemTributo>)args![0]!);
                return null;
            }
        }

        private static (NotaFiscalService svc, RepoStub repo) Criar()
        {
            var repo = DispatchProxy.Create<INotaFiscalRepository, RepoStub>();
            var mapper = new MapperConfiguration(c => c.AddProfile<NotaFiscalProfile>(), Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
            var svc = new NotaFiscalService(repo, null!, mapper, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!);
            return (svc, (RepoStub)(object)repo);
        }

        private static NotaFiscal NotaBase() => new()
        {
            IdNotaFiscal = 1,
            NumeroNota = 10,
            Serie = 1,
            Status = "REJEITADA",
            ChaveAcesso = "CHAVE",
            IdDestinatario = 5,
            TipoDestinatario = "CLIENTE",
            IdNaturezaOperacao = 3,
            TipoMovimento = "SAIDA",
            NotaFiscalItems =
            {
                new NotaFiscalItem { IdNotaFiscalItem = 100, IdProduto = 1, Item = 1, Quantidade = 1 },
                new NotaFiscalItem { IdNotaFiscalItem = 101, IdProduto = 2, Item = 2, Quantidade = 1 }
            }
        };

        [Theory]
        [InlineData("AUTORIZADA", null, false)]
        [InlineData("cancelada", null, false)]
        [InlineData("EM_PROCESSAMENTO", null, false)]
        [InlineData("REJEITADA", "123", false)]
        [InlineData("REJEITADA", null, true)]
        [InlineData("DIGITADA", "", true)]
        [InlineData(null, null, true)]
        public void StatusEditavel_regra(string? status, string? protocolo, bool esperado)
            => Assert.Equal(esperado, NotaFiscalService.StatusEditavel(status, protocolo));

        [Fact]
        public void Update_troca_destinatario_e_preserva_identificadores_e_status()
        {
            var (svc, _) = Criar();
            var nota = NotaBase();
            svc.AplicarUpdate(nota, new NotaFiscalUpdateDto { IdDestinatario = 9, Status = "  ", ChaveAcesso = "" });

            Assert.Equal(9, nota.IdDestinatario);
            Assert.Equal("REJEITADA", nota.Status);
            Assert.Equal("CHAVE", nota.ChaveAcesso);
            Assert.Equal(10, nota.NumeroNota);
            Assert.Equal(3, nota.IdNaturezaOperacao);
            Assert.Equal("SAIDA", nota.TipoMovimento);
            Assert.Equal(2, nota.NotaFiscalItems.Count); // sem itens no payload: preserva
        }

        [Fact]
        public void Update_itens_atualiza_adiciona_e_remove_sem_duplicar()
        {
            var (svc, repo) = Criar();
            var nota = NotaBase();
            svc.AplicarUpdate(nota, new NotaFiscalUpdateDto
            {
                Itens =
                {
                    new NotaFiscalItemUpdateDto { IdNotaFiscalItem = 100, IdProduto = 7, Quantidade = 4, Cfop = "5102" },
                    new NotaFiscalItemUpdateDto { IdNotaFiscalItem = 0, IdProduto = 8, Quantidade = 2 }
                }
            });

            Assert.Equal(2, nota.NotaFiscalItems.Count);
            var atual = nota.NotaFiscalItems.Single(i => i.IdNotaFiscalItem == 100);
            Assert.Equal(7, atual.IdProduto);
            Assert.Equal(4, atual.Quantidade);
            Assert.Equal("5102", atual.Cfop);
            Assert.Contains(nota.NotaFiscalItems, i => i.IdNotaFiscalItem == 0 && i.IdProduto == 8);
            Assert.DoesNotContain(nota.NotaFiscalItems, i => i.IdNotaFiscalItem == 101);
            Assert.Single(repo.ItensRemovidos);
            Assert.Equal(101, repo.ItensRemovidos[0].IdNotaFiscalItem);
        }

        [Fact]
        public void Update_item_de_outra_nota_gera_conflito()
        {
            var (svc, _) = Criar();
            Assert.Throws<GrupoTecnofix_Api.Utils.ConflictException>(() =>
                svc.AplicarUpdate(NotaBase(), new NotaFiscalUpdateDto
                {
                    Itens = { new NotaFiscalItemUpdateDto { IdNotaFiscalItem = 999 } }
                }));
        }
    }
}
