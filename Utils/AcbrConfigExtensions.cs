using Microsoft.Extensions.Configuration;

namespace GrupoTecnofix_Api.Utils
{
    public static class AcbrConfigExtensions
    {
        /// <summary>
        /// Chave da empresa na AcbrApi_integration (config AcbrApi:EmpresaKey).
        /// Falha cedo com mensagem clara, em vez de montar rotas inválidas ("api/nfe//emitir").
        /// </summary>
        public static string GetAcbrEmpresaKey(this IConfiguration configuration)
        {
            var key = configuration.GetSection("AcbrApi")["EmpresaKey"];

            if (string.IsNullOrWhiteSpace(key))
                throw new InvalidOperationException("Configuração 'AcbrApi:EmpresaKey' não definida.");

            return key.Trim();
        }
    }
}
