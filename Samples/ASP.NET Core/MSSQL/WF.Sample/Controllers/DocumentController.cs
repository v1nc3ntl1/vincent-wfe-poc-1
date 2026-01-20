using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using OptimaJet.Workflow.Core.Model;
using OptimaJet.Workflow.Core.Persistence;
using OptimaJet.Workflow.Core.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using WF.Sample.Business.DataAccess;
using WF.Sample.Business.Model;
using WF.Sample.Business.Workflow;
using WF.Sample.Domain;
using WF.Sample.Helpers;
using WF.Sample.Models;
using WF.Sample.MsSql.Entities;
using WF.Sample.MsSql.Implementation;

namespace WF.Sample.Controllers
{
    public class DocumentController : Controller
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly ITenantRepository _tenantRepository;
        private readonly IMapper _mapper;
        private int pageSize = 15;
        private readonly MultiTenantRuntimeManager _runtimeManager;
        public DocumentController(IDocumentRepository documentRepository, 
            IEmployeeRepository employeeRepository, 
            IMapper mapper, 
            MultiTenantRuntimeManager runtimeManager,
            ITenantRepository tenantRepository)
        {
            _documentRepository = documentRepository;
            _employeeRepository = employeeRepository;
            _mapper = mapper;
            _runtimeManager = runtimeManager;
            _tenantRepository = tenantRepository;
        }

        #region Index
        public ActionResult Index(int page = 1)
        {
            int count = 0;
            return View(new DocumentListModel<DocumentModel>()
            {
                Page = page,
                PageSize = pageSize,
                Docs = _documentRepository.Get(out count, page, pageSize).Select(GetDocumentModel<DocumentModel>).ToList(),
                Count = count,
            });
        }

        public async Task<ActionResult> Inbox(int page = 1)
        {
            var tenantId = GetCurrentTenantId();
            var runtime = _runtimeManager.GetRuntimeForTenant(tenantId);

            var identityId = CurrentUserSettings.GetCurrentUser(HttpContext).ToString();
            
            var inbox = await runtime.PersistenceProvider
                .GetInboxByIdentityIdAsync(identityId, Paging.Create(page, pageSize));
            
            int count = await runtime.PersistenceProvider.GetInboxCountByIdentityIdAsync(identityId);

            return View("Inbox", new DocumentListModel<InboxDocumentModel>()
            {
                Page = page,
                PageSize = pageSize,
                Docs = GetDocumentsByInbox(inbox),
                Count = count,
            });
        }

        public async Task<ActionResult> Outbox(int page = 1)
        {
            var tenantId = GetCurrentTenantId();
            var runtime = _runtimeManager.GetRuntimeForTenant(tenantId);

            var identityId = CurrentUserSettings.GetCurrentUser(HttpContext).ToString();
            
            var outbox = await runtime.PersistenceProvider
                .GetOutboxByIdentityIdAsync(identityId, Paging.Create(page, pageSize));
            
            int count = await runtime.PersistenceProvider.GetOutboxCountByIdentityIdAsync(identityId);
            
            return View("Outbox", new DocumentListModel<OutboxDocumentModel>()
            {
                Page = page,
                Docs =  GetDocumentsByOutbox(outbox),
                PageSize = pageSize,
                Count = count,
            });
        }
        
        #endregion

        #region Edit
        public async Task<ActionResult> Edit(Guid? Id)
        {
            DocumentModel model = null;

            if(Id.HasValue)
            {
                Document d = _documentRepository.Get(Id.Value);
                if(d != null)
                {
                    var tenantId = "Tenant_Tenant1";
                    await CreateWorkflowIfNotExists(d, Id.Value, tenantId);
                    var history = await GetApprovalHistory(Id.Value);
                    
                    model = new DocumentModel()
                                {
                                    Id = d.Id,
                                    AuthorId = d.AuthorId,
                                    AuthorName = d.Author.Name,
                                    Comment = d.Comment,
                                    ManagerId = d.ManagerId,
                                    ManagerName =
                                        d.ManagerId.HasValue ? d.Manager.Name : string.Empty,
                                    Name = d.Name,
                                    Number = d.Number,
                                    StateName = d.StateName,
                                    Sum = d.Sum,
                                    Commands = await GetCommands(Id.Value),
                                    AvailiableStates = await GetStates(Id.Value),
                                    HistoryModel = new DocumentHistoryModel{Items = history},
                                    Like = d.Like
                                };
                }
                
            }
            else
            {
                Guid userId = CurrentUserSettings.GetCurrentUser(HttpContext);
                model = new DocumentModel()
                        {
                            AuthorId = userId,
                            AuthorName = _employeeRepository.GetNameById(userId),
                            StateName = "Vacation request created"
                        };
            }

            return View(model);
        }
        
        public async Task<ActionResult> ExecuteCommand(Guid Id, DocumentModel model, string command)
        {
            await ExecuteCommand(Id, command, model);
            return RedirectToAction("Inbox");
            
        }
        
        [HttpPost]
        public async Task<ActionResult> Edit(Guid? Id, DocumentModel model, string button, string action = "")
        {
         
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            Document doc = _mapper.Map<Document>(model);

            try
            {
                doc = _documentRepository.InsertOrUpdate(doc);

                if (doc == null)
                {
                    ModelState.AddModelError("", "Row not found!");
                    return View(model);
                }
            }
            catch (Exception ex)
            {
                var sb = new StringBuilder("Save error. " + ex.Message);
                if (ex.InnerException != null)
                    sb.AppendLine(ex.InnerException.Message);
                ModelState.AddModelError("", sb.ToString());
                return View(model);
            }

            if (button == "SaveAndExit" || button == "SaveAndExitV2")
                return RedirectToAction("Index");
            if (button != "Save" && button != "SaveV2")
            {
                await ExecuteCommand(doc.Id, button, model);
            }
            return string.IsNullOrWhiteSpace(action) ? RedirectToAction("Edit", new { tenantId = "Tenant_Tenant1" }) : RedirectToAction(action, new { doc.Id });

        }

        #region Tenant Test

        public async Task<ActionResult> EditV2(Guid? Id)
        {
            DocumentModel model = null;

            if (Id.HasValue)
            {
                Document d = _documentRepository.Get(Id.Value);
                if (d != null)
                {
                    var tenantId = GetCurrentTenantId();
                    await CreateWorkflowIfNotExists(d, Id.Value, tenantId);
                    var history = await GetApprovalHistory(Id.Value);

                    model = new DocumentModel()
                    {
                        Id = d.Id,
                        AuthorId = d.AuthorId,
                        AuthorName = d.Author.Name,
                        Comment = d.Comment,
                        ManagerId = d.ManagerId,
                        ManagerName =
                                        d.ManagerId.HasValue ? d.Manager.Name : string.Empty,
                        Name = d.Name,
                        Number = d.Number,
                        StateName = d.StateName,
                        Sum = d.Sum,
                        Commands = await GetCommands(Id.Value),
                        AvailiableStates = await GetStates(Id.Value),
                        HistoryModel = new DocumentHistoryModel { Items = history },
                        Like = d.Like
                    };
                }

            }
            else
            {
                Guid userId = CurrentUserSettings.GetCurrentUser(HttpContext);
                model = new DocumentModel()
                {
                    AuthorId = userId,
                    AuthorName = _employeeRepository.GetNameById(userId),
                    StateName = "Vacation request created"
                };
            }

            return View(model);
        }

        [HttpPost]
        public async Task<ActionResult> EditV2(Guid? Id, DocumentModel model, string button)
        {
            return await Edit(Id, model, button, "EditV2");
        }

        #endregion
            #endregion

            #region Delete

        public async Task<ActionResult> DeleteRows(Guid[] ids)
        {
            if (ids == null || ids.Length == 0)
                return Content("Items not selected");

            var tenantId = GetCurrentTenantId();
            var runtime = _runtimeManager.GetRuntimeForTenant(tenantId);

            try
            {
                foreach (var id in ids)
                {
                    await runtime.PersistenceProvider.DeleteProcessAsync(id);
                }
                
                _documentRepository.Delete(ids);
                
            }
            catch (Exception ex)
            {
                return Content(ex.Message);
            }

            return Content("Rows deleted");
        }
        #endregion

        #region Workflow
        private async Task<DocumentCommandModel[]> GetCommands(Guid id)
        {
            var result = new List<DocumentCommandModel>();
            var tenantId = GetCurrentTenantId();
            var runtime = _runtimeManager.GetRuntimeForTenant(tenantId);

            var commands = await runtime.GetAvailableCommandsAsync(id, CurrentUserSettings.GetCurrentUser(HttpContext).ToString());
            foreach (var workflowCommand in commands)
            {
                if (result.Count(c => c.key == workflowCommand.CommandName) == 0)
                    result.Add(new DocumentCommandModel() { key = workflowCommand.CommandName, value = workflowCommand.LocalizedName, Classifier = workflowCommand.Classifier });
            }
            return result.ToArray();
        }

        private async Task<Dictionary<string, string>> GetStates(Guid id)
        {
            var tenantId = GetCurrentTenantId();
            var runtime = _runtimeManager.GetRuntimeForTenant(tenantId);

            var result = new Dictionary<string, string>();
            var states = await runtime.GetAvailableStateToSetAsync(id);
            foreach (var state in states)
            {
                if (!result.ContainsKey(state.Name))
                    result.Add(state.Name, state.VisibleName);
            }
            return result;

        }

        private async Task ExecuteCommand(Guid id, string commandName, DocumentModel document)
        {
            var currentUser = CurrentUserSettings.GetCurrentUser(HttpContext).ToString();

            var tenantId = GetCurrentTenantId();
            var runtime = _runtimeManager.GetRuntimeForTenant(tenantId);

            if (commandName.Equals("SetState", StringComparison.InvariantCultureIgnoreCase))
            {
                if (string.IsNullOrEmpty(document.StateNameToSet))
                    return;
                
                var setStateParams = new SetStateParams(id,document.StateNameToSet)
                {
                    IdentityId = currentUser,
                    ImpersonatedIdentityId = currentUser
                }.AddTemporaryParameter("Comment",document.Comment);

                await runtime.SetStateAsync(setStateParams);
              
                return;
            }

            if (commandName.Equals("Resume", StringComparison.InvariantCultureIgnoreCase))
            {
                if (string.IsNullOrEmpty(document.StateNameToSet))
                    return;
                var pi = await runtime.GetProcessInstanceAndFillProcessParametersAsync(id);

                var activity = pi.ProcessScheme.Activities.FirstOrDefault(a => a.IsForSetState && a.State.Equals(document.StateNameToSet, StringComparison.OrdinalIgnoreCase));

                if (activity == null)
                {
                    return;
                }
                var resumeParams = new ResumeParams(id,activity.Name)
                {
                    IdentityId = currentUser,
                    ImpersonatedIdentityId = currentUser
                }.AddTemporaryParameter("Comment",document.Comment);

                await runtime.ResumeAsync(resumeParams);
                return;
            }

            var commands = await runtime.GetAvailableCommandsAsync(id, currentUser);

            var command =
                commands.FirstOrDefault(
                    c => c.CommandName.Equals(commandName, StringComparison.CurrentCultureIgnoreCase));
            
            if (command == null)
                return;

            DocumentModel1 documentModel1 = GetDocumentModel1(document);
            command.SetParameter("DocumentModel", documentModel1, persist: true);
            command.SetParameter("Like", document.Like, persist: true);

            if (command.Parameters.Count(p => p.ParameterName == "Comment") == 1)
                command.Parameters.Single(p => p.ParameterName == "Comment").Value = document.Comment ?? string.Empty;

            await runtime.ExecuteCommandAsync(command,currentUser,currentUser);
        }

        private DocumentModel1 GetDocumentModel1(DocumentModel document)
        {
            var documentModel1 = new DocumentModel1()
            {
                Id = document.Id,
                AuthorId = document.AuthorId,
                Comment = document.Comment,
                ManagerId = document.ManagerId,
                Name = document.Name,
                Number = document.Number,
                Sum = document.Sum
            };
            return documentModel1;
        }

        private async Task CreateWorkflowIfNotExists(Document d, Guid id, string tenantId)
        {
            var runtime = _runtimeManager.GetRuntimeForTenant(tenantId);

            if (await runtime.IsProcessExistsAsync(id))
                return;


            var currentUser = CurrentUserSettings.GetCurrentUser(HttpContext).ToString();

            //await runtime.CreateInstanceAsync("SimpleWF", id);
            var createInstanceParameters = new CreateInstanceParams("SimpleWF", id)
            {
                //TenantId = tenantId // ✅ built-in tenant support
            }
            .AddPersistentParameter("RequestorName", d.Name);

            await runtime.CreateInstanceAsync(createInstanceParameters);
        }

        #endregion

        private TDoc GetDocumentModel<TDoc>(Document d)
            where TDoc:DocumentModel, new()
        {
            return new TDoc()
            {
                Id = d.Id,
                AuthorId = d.AuthorId,
                AuthorName = d.Author.Name,
                Comment = d.Comment,
                ManagerId = d.ManagerId,
                ManagerName = d.ManagerId.HasValue ? d.Manager.Name : string.Empty,
                Name = d.Name,
                Number = d.Number,
                StateName = d.StateName,
                Sum = d.Sum
            };
        }

        private List<InboxDocumentModel> GetDocumentsByInbox(List<InboxItem> inbox)
        {
            var ids = inbox.Select(x => x.ProcessId).Distinct().ToList();
            
            var documents = _documentRepository.GetByIds(ids)
                .ToDictionary(x=>x.Id, x=>x);
            
            var docs = new List<InboxDocumentModel>();
            
            foreach (var inboxItem in inbox)
            {
                InboxDocumentModel doc;
                
                //if document is exists
                if (documents.TryGetValue(inboxItem.ProcessId, out Document _doc))
                {
                    doc = GetDocumentModel<InboxDocumentModel>(_doc);
                }
                else
                {
                    doc = new InboxDocumentModel();
                    doc.Id = inboxItem.ProcessId;
                    doc.IsCorrect = false;
                    doc.StateName = DocumentModel.NotFoundError;
                }

                doc.AvailableCommands = inboxItem.AvailableCommands;
                doc.AddingDate = inboxItem.AddingDate.ToString();
                docs.Add(doc);
            }

            return docs;
        }
        
        private List<OutboxDocumentModel> GetDocumentsByOutbox(List<OutboxItem> outbox)
        {
            var ids = outbox.Select(x => x.ProcessId).Distinct().ToList();
            
            var documents = _documentRepository.GetByIds(ids)
                .ToDictionary(x=>x.Id, x=>x);
            
            var docs = new List<OutboxDocumentModel>();
            
            foreach (var outboxItem in outbox)
            {
                OutboxDocumentModel doc;
                
                //if document is exists
                if (documents.TryGetValue(outboxItem.ProcessId, out Document _doc))
                {
                    doc = GetDocumentModel<OutboxDocumentModel>(_doc);
                }
                else
                {
                    doc = new OutboxDocumentModel();
                    doc.Id = outboxItem.ProcessId;
                    doc.IsCorrect = false;
                    doc.StateName = DocumentModel.NotFoundError;
                }

                doc.ApprovalCount = outboxItem.ApprovalCount;
                doc.FirstApprovalTime = outboxItem.FirstApprovalTime;
                doc.LastApprovalTime = outboxItem.LastApprovalTime;
                doc.LastApproval = outboxItem.LastApproval;
                docs.Add(doc);
            }

            return docs;
        }
        
        private async Task<List<DocumentApprovalHistory>> GetApprovalHistory(Guid id)
        {
            var tenantId = GetCurrentTenantId();
            var runtime = _runtimeManager.GetRuntimeForTenant(tenantId);

            var approvalHistory = await runtime.PersistenceProvider
                .GetApprovalHistoryByProcessIdAsync(id);
            var employees =  _employeeRepository.GetAll();
            List<DocumentApprovalHistory> histories = new List<DocumentApprovalHistory>();
            foreach (var item in approvalHistory)
            {
                Employee employee = null;
                if (Guid.TryParse(item.IdentityId,  out id) )
                {
                    employee = employees.FirstOrDefault(x => x.Id == id);
                }

                var allowedTo = new List<string>();
                foreach (var user in item.AllowedTo)
                {
                    //Get name if it's Guid
                    if(Guid.TryParse(user, out Guid guid))
                    {
                        allowedTo.Add(employees.FirstOrDefault(x => x.Id == guid)?.Name??user);
                    }
                    else
                    {
                        allowedTo.Add(user);
                    }
                }
                
                histories.Add(new DocumentApprovalHistory()
                {
                    Id = item.Id,
                    ProcessId = item.ProcessId,
                    IdentityId  = item.IdentityId,
                    AllowedTo  = string.Join(",", allowedTo),
                    TransitionTime  = item.TransitionTime,
                    Sort  = item.Sort,
                    InitialState  = item.InitialState,
                    DestinationState  = item.DestinationState,
                    TriggerName  = item.TriggerName,
                    Commentary  = item.Commentary,
                    Employee = employee
                });
            }

            return histories;
        }

        private string GetCurrentTenantId()
        {
            var currentTenant = TenantHelper.GetCurrentTenant(HttpContext);

            if (!string.IsNullOrEmpty(currentTenant))
                return currentTenant;
            // Get tenant from employee
            var identityId = CurrentUserSettings.GetCurrentUser(HttpContext);

            var tenants = _employeeRepository.GetTenants(identityId);

            if (tenants.Count > 0)
                return $"Tenant_{tenants[0]}";

            // Get tenant from header
            var tenantId = HttpContext?.Request.Headers["X-Tenant-Id"].FirstOrDefault();

            // Or from query string
            if (string.IsNullOrEmpty(tenantId))
                tenantId = HttpContext?.Request.Query["tenantId"].FirstOrDefault();

            return tenantId ?? "Tenant_Tenant1"; // Default tenant
        }
    }
}
