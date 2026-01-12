using System.Collections.Generic;
using System.Threading.Tasks;
using WF.Sample.Domain;

namespace WF.Sample.Business.DataAccess
{
    public interface ISchemeActionMappingRepository
    {
        /// <summary>
        /// Get all action names allowed for a specific scheme code
        /// </summary>
        Task<List<string>> GetActionNamesBySchemeCodeAsync(string schemeCode);

        /// <summary>
        /// Get all scheme-action mappings as a dictionary (for JavaScript consumption)
        /// </summary>
        Task<Dictionary<string, List<string>>> GetAllSchemeMappingsAsync();

        /// <summary>
        /// Get all mappings for administration UI
        /// </summary>
        Task<List<SchemeActionMapping>> GetAllMappingsAsync();

        /// <summary>
        /// Add or update a mapping
        /// </summary>
        Task UpsertMappingAsync(string schemeCode, string actionName, bool isEnabled);

        /// <summary>
        /// Delete a mapping
        /// </summary>
        Task DeleteMappingAsync(string schemeCode, string actionName);

        /// <summary>
        /// Bulk insert mappings for a scheme
        /// </summary>
        Task BulkInsertMappingsAsync(string schemeCode, List<string> actionNames);
    }
}
