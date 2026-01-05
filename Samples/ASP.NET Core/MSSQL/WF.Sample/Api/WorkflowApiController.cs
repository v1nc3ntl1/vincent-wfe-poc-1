using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OptimaJet.Workflow.Core.Runtime;
using System;
using WF.Sample.Business.DataAccess;
using WF.Sample.Business.Model;
using WF.Sample.Business.Workflow;
using WF.Sample.Models;

namespace WF.Sample.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class WorkflowApiController : ControllerBase
    {
        private readonly IDocumentRepository _documentRepository;

        public WorkflowApiController(IDocumentRepository documentRepository)
        {
            _documentRepository = documentRepository;
        }

        [HttpGet("status")]
        public IActionResult GetStatus()
        {
            var statuses = WorkflowInit.Runtime.AssignmentApi.GetAssignmentStatuses();

            // Generate a string representation of statuses
            var statusList = string.Join(", ", statuses);
            return Ok(new { Status = "Workflow Engine is running", Details = statusList });
        }

        [HttpGet("GetId")]
        public IActionResult GetId(string Id)
        {
            DocumentModel model = null;

            if (string.IsNullOrEmpty(Id))
            {
                return BadRequest("Id parameter is required.");
            }

            var isValidGuid = Guid.TryParse(Id, out Guid guidValue);
            if (!isValidGuid || guidValue == Guid.Empty)
            {
                return BadRequest("Invalid Id parameter.");
            }

            Document d = _documentRepository.Get(guidValue);
            if (d == null)
            {
                return NotFound("Document not found.");
            }
            return Ok(new { Document = d });
        }

    }
}
