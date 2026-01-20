using OptimaJet.Workflow.Core.Builder;
using OptimaJet.Workflow.Core.Parser;
using OptimaJet.Workflow.Core.Runtime;
using OptimaJet.Workflow.Migrator;
using OptimaJet.Workflow.Plugins;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Xml.Linq;
using WF.Sample.Business.DataAccess;
using WF.Sample.Business.Migrations;
using WF.Sample.Business.Plugins;
using WF.Sample.Business.Tenant;

namespace WF.Sample.Business.Workflow
{
    public class MultiTenantRuntimeManager
    {
        private readonly Dictionary<string, WorkflowRuntime> _runtimes;
        private readonly IDataServiceProvider _dataServiceProvider;
        private readonly IWorkflowProviderFactory _providerFactory;

        public MultiTenantRuntimeManager(
            IDataServiceProvider dataServiceProvider,
            List<TenantConfig> tenantConfigs,
            IWorkflowProviderFactory providerFactory)
        {
            _dataServiceProvider = dataServiceProvider;
            _providerFactory = providerFactory;
            _runtimes = new Dictionary<string, WorkflowRuntime>();

            foreach (var config in tenantConfigs)
            {
                var runtime = CreateRuntimeForTenant(config);
                _runtimes[config.Name] = runtime;
            }
        }

        private WorkflowRuntime CreateRuntimeForTenant(TenantConfig config)
        {
            // Use the factory to create the provider
            var provider = _providerFactory.CreateProvider(config.ConnectionString);

            // Create plugins (same for all tenants, or customize per tenant)
            var loopPlugin = new LoopPlugin();
            var filePlugin = new FilePlugin();
            var approvalPlugin = new ApprovalPlugin();
            var assignmentPlugin = new AssignmentPlugin();
            var auditPlugin = new AuditPlugin<TEnumActions, TEnumActionsAsync, TEnumConditions, TEnumConditionsAsync>(
                new AuditRepository());

            // Subscribe to events
            assignmentPlugin.OnDeadlineToCompleteAsync += WorkflowInit.CheckDeadlineToCompleteAsync;
            assignmentPlugin.OnDeadlineToStartAsync += WorkflowInit.CheckDeadlineToStartAsync;
            approvalPlugin.GetUserNamesByIds += WorkflowInit.GeUserNamesByIds;

            var basicPlugin = new BasicPlugin();
            basicPlugin.ApproversInStageAsync += WorkflowInit.ApproversInStageAsync;
            basicPlugin.UsersInRoleAsync += WorkflowInit.UsersInRoleAsync;
            basicPlugin.CheckPredefinedActorAsync += WorkflowInit.CheckPredefinedActorAsync;
            basicPlugin.GetPredefinedIdentitiesAsync += WorkflowInit.GetPredefinedIdentitiesAsync;
            basicPlugin.UpdateDocumentStateAsync += WorkflowInit.UpdateDocumentStateAsync;
            basicPlugin.WithActors(new List<string>() { "Manager", "Author" });

            var externalParametersProvider = new ExternalParametersProvider();
            externalParametersProvider.GetDocument += WorkflowInit.GetDocument;

            // Create builder with tenant-specific provider
            var builder = new WorkflowBuilder<XElement>(
                provider,
                new XmlWorkflowParser(),
                provider
            ).WithDefaultCache();

            // Create runtime instance
            var runtime = new WorkflowRuntime();

            runtime.GetUsersWithIdentitiesAsync += WorkflowInit.GetUsersWithIdentitiesAsync;
            runtime.GetUserByIdentityAsync += WorkflowInit.GetUserById;
            runtime.AssignmentApi.OnUpdateAssignment += WorkflowInit.OnUpdateAssignment;
            runtime.AssignmentApi.OnPostUpdateAssignment += WorkflowInit.OnPostUpdateAssignment;
            runtime.GetCustomTimerValueAsync += WorkflowInit.GetCustomTimerValueAsync;

            runtime
                .WithBuilder(builder)
                .WithActionProvider(new ActionProvider(_dataServiceProvider))
                .WithRuleProvider(new RuleProvider(_dataServiceProvider))
                .WithDesignerAutocompleteProvider(new AutoCompleteProvider())
                .WithPersistenceProvider(provider) // Tenant-specific provider!
                .SwitchAutoUpdateSchemeBeforeGetAvailableCommandsOn()
                .RegisterAssemblyForCodeActions(Assembly.GetExecutingAssembly())
                .WithPlugins(null, basicPlugin, loopPlugin, filePlugin, approvalPlugin, assignmentPlugin, auditPlugin)
                .WithExternalParametersProvider(externalParametersProvider)
                .CodeActionsDebugOn()
                .RunMigrations()
                .RunCustomMigration(typeof(Migration2000010CreateObjects).Assembly)
                .EnableCodeActions()
                .AsSingleServer()
                .Start();

            return runtime;
        }

        public WorkflowRuntime GetRuntimeForTenant(string tenantId)
        {
            if (_runtimes.TryGetValue(tenantId, out var runtime))
            {
                return runtime;
            }

            // Return default runtime or throw exception
            throw new KeyNotFoundException($"No runtime found for tenant: {tenantId}");
        }
    }
}
