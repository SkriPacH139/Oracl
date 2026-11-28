using System.Threading.Tasks;

namespace OracleBureau
{
    internal interface IBureauOracle
    {
        Task<string> GenerateCaseAsync(string prompt, string action, int seed);
        Task<string> AuditAsync(string prompt);
    }
}
