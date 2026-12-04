using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Auth
{
    public static class DbSeed
    {
        public static async Task SeedAsync(AppDbContext db)
        {
            // PERFIL ADMIN_SISTEMA
            var perfilAdmin = await db.Perfis.FirstOrDefaultAsync(p => p.Nome == "ADMIN_SISTEMA");
            if (perfilAdmin == null)
            {
                perfilAdmin = new Perfi { Nome = "ADMIN_SISTEMA" };
                db.Perfis.Add(perfilAdmin);
                await db.SaveChangesAsync();
            }

            // PERMISSÕES DA SEPARAÇÃO DE PEDIDOS (expedição) + concessão ao ADMIN_SISTEMA
            var novasPermissoes = new[]
            {
                (Codigo: "separacaopedidos.read", Descricao: "Separação de pedidos - visualizar"),
                (Codigo: "separacaopedidos.create", Descricao: "Separação de pedidos - separar/estornar"),
                (Codigo: "notafiscal.delete", Descricao: "Nota fiscal - excluir (não transmitida)"),
                (Codigo: "notafiscal.transmit", Descricao: "Nota fiscal - transmitir"),
                (Codigo: "financeiro.receber.read", Descricao: "Financeiro - contas a receber - visualizar"),
                (Codigo: "financeiro.receber.create", Descricao: "Financeiro - contas a receber - criar"),
                (Codigo: "financeiro.receber.update", Descricao: "Financeiro - contas a receber - alterar"),
                (Codigo: "financeiro.receber.delete", Descricao: "Financeiro - contas a receber - excluir/cancelar"),
                (Codigo: "financeiro.pagar.read", Descricao: "Financeiro - contas a pagar - visualizar"),
                (Codigo: "financeiro.pagar.create", Descricao: "Financeiro - contas a pagar - criar"),
                (Codigo: "financeiro.pagar.update", Descricao: "Financeiro - contas a pagar - alterar"),
                (Codigo: "financeiro.pagar.delete", Descricao: "Financeiro - contas a pagar - excluir/cancelar"),
                (Codigo: "financeiro.cobranca.read", Descricao: "Financeiro - cobranca - visualizar"),
                (Codigo: "financeiro.cobranca.create", Descricao: "Financeiro - cobranca - gerar remessa/processar retorno"),
                (Codigo: "financeiro.cobranca.update", Descricao: "Financeiro - cobranca - alterar"),
                (Codigo: "financeiro.cobranca.delete", Descricao: "Financeiro - cobranca - excluir"),
                (Codigo: "financeiro.cadastros.read", Descricao: "Financeiro - cadastros (contas, plano, tipos) - visualizar"),
                (Codigo: "financeiro.cadastros.create", Descricao: "Financeiro - cadastros - criar"),
                (Codigo: "financeiro.cadastros.update", Descricao: "Financeiro - cadastros - alterar"),
                (Codigo: "financeiro.cadastros.delete", Descricao: "Financeiro - cadastros - excluir"),
                (Codigo: "financeiro.baixar", Descricao: "Financeiro - baixar parcelas"),
                (Codigo: "financeiro.estornar", Descricao: "Financeiro - estornar baixas"),
                (Codigo: "relatorios.read", Descricao: "Relatórios - visualizar"),
                (Codigo: "relatorios.export", Descricao: "Relatórios - exportar (Excel)"),
                (Codigo: "naoconformidades.read", Descricao: "Não conformidades - visualizar"),
                (Codigo: "naoconformidades.create", Descricao: "Não conformidades - criar"),
                (Codigo: "naoconformidades.update", Descricao: "Não conformidades - alterar"),
                (Codigo: "naoconformidades.delete", Descricao: "Não conformidades - excluir"),
                (Codigo: "inventario.read", Descricao: "Inventário - visualizar"),
                (Codigo: "inventario.create", Descricao: "Inventário - abrir"),
                (Codigo: "inventario.update", Descricao: "Inventário - contar, confirmar (ajusta saldo dos lotes) e abandonar")
            };
            foreach (var np in novasPermissoes)
            {
                var perm = await db.Permissoes.FirstOrDefaultAsync(p => p.Codigo == np.Codigo);
                if (perm == null)
                {
                    perm = new Permisso { Codigo = np.Codigo, Descricao = np.Descricao, Ativo = true };
                    db.Permissoes.Add(perm);
                    await db.SaveChangesAsync();
                }

                var concedida = await db.PerfisPermissoes
                    .AnyAsync(x => x.IdPerfil == perfilAdmin.IdPerfil && x.IdPermissao == perm.IdPermissao);
                if (!concedida)
                {
                    db.PerfisPermissoes.Add(new PerfisPermisso { IdPerfil = perfilAdmin.IdPerfil, IdPermissao = perm.IdPermissao });
                    await db.SaveChangesAsync();
                }
            }

            // USUÁRIO ADMIN
            var admin = await db.Usuarios.FirstOrDefaultAsync(u => u.Login == "admin");
            if (admin == null)
            {
                admin = new Usuario
                {
                    NomeCompleto = "Administrador do Sistema",
                    NomeExibicao = "Admin",
                    Login = "admin",
                    Email = "admin@empresa.com",
                    SenhaHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                    Ativo = true
                };

                db.Usuarios.Add(admin);
                await db.SaveChangesAsync();
            }

            // VÍNCULO USUÁRIO x PERFIL
            var vinculo = await db.UsuariosPerfis
                .FirstOrDefaultAsync(x => x.IdUsuario == admin.IdUsuario && x.IdPerfil == perfilAdmin.IdPerfil);

            if (vinculo == null)
            {
                db.UsuariosPerfis.Add(new UsuariosPerfi
                {
                    IdUsuario = admin.IdUsuario,
                    IdPerfil = perfilAdmin.IdPerfil
                });

                await db.SaveChangesAsync();
            }
        }
    }
}
