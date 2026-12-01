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
                (Codigo: "notafiscal.transmit", Descricao: "Nota fiscal - transmitir")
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
