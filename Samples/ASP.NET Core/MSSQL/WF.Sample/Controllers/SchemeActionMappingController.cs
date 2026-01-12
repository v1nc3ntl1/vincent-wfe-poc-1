using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;
using WF.Sample.Business.DataAccess;
using WF.Sample.Domain;

namespace WF.Sample.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SchemeActionMappingController : ControllerBase
    {
        private readonly ISchemeActionMappingRepository _repository;

        public SchemeActionMappingController(ISchemeActionMappingRepository repository)
        {
            _repository = repository;
        }

        /// <summary>
        /// GET: api/SchemeActionMapping
        /// Get all scheme-action mappings
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<Dictionary<string, List<string>>>> GetAll()
        {
            var mappings = await _repository.GetAllSchemeMappingsAsync();
            return Ok(mappings);
        }

        /// <summary>
        /// GET: api/SchemeActionMapping/{schemeCode}
        /// Get actions for a specific scheme
        /// </summary>
        [HttpGet("{schemeCode}")]
        public async Task<ActionResult<List<string>>> GetBySchemeCode(string schemeCode)
        {
            var actions = await _repository.GetActionNamesBySchemeCodeAsync(schemeCode);
            return Ok(actions);
        }

        /// <summary>
        /// GET: api/SchemeActionMapping/admin/all
        /// Get all mappings with full details (for admin UI)
        /// </summary>
        [HttpGet("admin/all")]
        public async Task<ActionResult<List<SchemeActionMapping>>> GetAllMappings()
        {
            var mappings = await _repository.GetAllMappingsAsync();
            return Ok(mappings);
        }

        /// <summary>
        /// POST: api/SchemeActionMapping
        /// Add or update a single mapping
        /// </summary>
        [HttpPost]
        public async Task<ActionResult> UpsertMapping([FromBody] UpsertMappingRequest request)
        {
            await _repository.UpsertMappingAsync(request.SchemeCode, request.ActionName, request.IsEnabled);
            return Ok(new { message = "Mapping saved successfully" });
        }

        /// <summary>
        /// POST: api/SchemeActionMapping/bulk
        /// Bulk insert mappings for a scheme (replaces existing)
        /// </summary>
        [HttpPost("bulk")]
        public async Task<ActionResult> BulkInsert([FromBody] BulkInsertRequest request)
        {
            await _repository.BulkInsertMappingsAsync(request.SchemeCode, request.ActionNames);
            return Ok(new { message = $"Bulk insert completed for scheme: {request.SchemeCode}" });
        }

        /// <summary>
        /// DELETE: api/SchemeActionMapping/{schemeCode}/{actionName}
        /// Delete a specific mapping
        /// </summary>
        [HttpDelete("{schemeCode}/{actionName}")]
        public async Task<ActionResult> Delete(string schemeCode, string actionName)
        {
            await _repository.DeleteMappingAsync(schemeCode, actionName);
            return Ok(new { message = "Mapping deleted successfully" });
        }
    }

    // Request DTOs
    public class UpsertMappingRequest
    {
        public string SchemeCode { get; set; }
        public string ActionName { get; set; }
        public bool IsEnabled { get; set; }
    }

    public class BulkInsertRequest
    {
        public string SchemeCode { get; set; }
        public List<string> ActionNames { get; set; }
    }
}
