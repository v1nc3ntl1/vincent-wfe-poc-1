using Microsoft.AspNetCore.Mvc;
using OptimaJet.Workflow;
using OptimaJet.Workflow.Core.Runtime;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using WF.Sample.Business.DataAccess;
using WF.Sample.Business.Workflow;
using WF.Sample.Helpers;


namespace WF.Sample.Controllers
{
    public class DesignerController : Controller
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly ISchemeActionMappingRepository _schemeActionMappingRepository;
        private readonly IWorkflowActionProvider _actionProvider;

        public DesignerController(
            IEmployeeRepository employeeRepository,
            ISchemeActionMappingRepository schemeActionMappingRepository,
            IWorkflowActionProvider actionProvider)
        {
            _employeeRepository = employeeRepository;
            _schemeActionMappingRepository = schemeActionMappingRepository;
            _actionProvider = actionProvider;
        }

        public async Task<ActionResult> Index(string schemeName)
        {
            // Get current employee ID
            var currentEmployeeId = CurrentUserSettings.GetCurrentUser(HttpContext);
            
            // Get scheme codes that this employee has access to (via tenant)
            var employeeSchemeCodes = _employeeRepository.GetSchemeCodesByEmployeeId(currentEmployeeId);
            
            // Get ALL scheme-to-actions mappings from database
            var allSchemeMappings = await _schemeActionMappingRepository.GetAllSchemeMappingsAsync();
            
            // Filter to only include schemes that the employee has access to
            var filteredSchemeMappings = allSchemeMappings
                .Where(kvp => employeeSchemeCodes.Contains(kvp.Key))
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
            
            // Check if employeeSchemeCodes is not null or empty
            if (employeeSchemeCodes != null && employeeSchemeCodes.Any())
            {
                // Serialize to JSON for JavaScript consumption (Mode2)
                ViewBag.SchemeActionMappings = JsonSerializer.Serialize(filteredSchemeMappings);

                // Add a flag to indicate that custom notes should be displayed
                ViewBag.ShowCustomNotes = true;
            }
            else
            {
                ViewBag.ShowCustomNotes = false;
            }
            
            return View();
        }

        /// <summary>
        /// GET: /Designer/GetCustomActions
        /// Returns all custom actions registered in ActionProvider
        /// </summary>
        [HttpGet]
        public ActionResult<List<string>> GetCustomActions()
        {
            // Get all actions from ActionProvider (uses empty schemeCode as it's not scheme-specific)
            //var allActions = _actionProvider.GetActions(string.Empty, NamesSearchType.All);
            var allActions = new List<string>() { "CollectCustomFields", "MyAsyncAction", "ParamSetAction" , "MyAction" };
            return Ok(allActions);
        }
        
        public async Task<ActionResult> API()
        {
            Stream filestream = null;
            var isPost = Request.Method.Equals("POST", StringComparison.OrdinalIgnoreCase);
            if (isPost && Request.Form !=null && Request.Form.Files != null && Request.Form.Files.Count > 0)
                filestream = Request.Form.Files[0].OpenReadStream();

            var pars = new NameValueCollection();
            foreach (var q in Request.Query)
            {
                pars.Add(q.Key, q.Value.First());
            }

            bool hasTenant = false;
            if (isPost)
            {
                var parsKeys = pars.AllKeys;
                //foreach (var key in Request.Form.AllKeys)
                foreach (string key in Request.Form.Keys)
                {
                    if (string.Equals(key, "TenantId", StringComparison.OrdinalIgnoreCase))
                    {
                        hasTenant = true;
                    }
                    if (!parsKeys.Contains(key))
                    {
                        pars.Add(key, Request.Form[key]);
                    }
                }
            }

            var operation = pars["operation"].ToLower();

            pars.Add("tenantid", "tenant1");
            if (string.Equals(operation, "savescheme", StringComparison.OrdinalIgnoreCase))
            {
                
            }

            (string res, bool hasError) = await WorkflowInit.Runtime.DesignerAPIAsync(pars, filestream);
            
            if (operation == "downloadscheme" && !hasError)
                return File(Encoding.UTF8.GetBytes(res), "text/xml");

            return Content(res);
        }

     }
}
