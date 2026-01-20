using OptimaJet.Workflow.Core.Model;
using OptimaJet.Workflow.Core.Runtime;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using WF.Sample.Business.DataAccess;
using WF.Sample.Domain;

namespace WF.Sample.Business.Workflow
{
    public class ActionProvider : IWorkflowActionProvider
    {
        private readonly Dictionary<string, Action<ProcessInstance, WorkflowRuntime, string>> _actions = new Dictionary<string, Action<ProcessInstance, WorkflowRuntime, string>>();

        private readonly Dictionary<string, Func<ProcessInstance, WorkflowRuntime, string, CancellationToken, Task>> _asyncActions =
            new Dictionary<string, Func<ProcessInstance, WorkflowRuntime, string, CancellationToken, Task>>();

        private readonly Dictionary<string, Func<ProcessInstance, WorkflowRuntime, string, bool>> _conditions =
            new Dictionary<string, Func<ProcessInstance, WorkflowRuntime, string, bool>>();

        private readonly Dictionary<string, Func<ProcessInstance, WorkflowRuntime, string, CancellationToken, Task<bool>>> _asyncConditions =
            new Dictionary<string, Func<ProcessInstance, WorkflowRuntime, string, CancellationToken, Task<bool>>>();

        private readonly IDataServiceProvider _dataServiceProvider;
        private readonly Random _random = new Random();

        public ActionProvider(IDataServiceProvider dataServiceProvider)
        {
            _dataServiceProvider = dataServiceProvider;
            //Register your actions in _actions and _asyncActions dictionaries
            _actions.Add("MyAction", MyAction); //sync
            _asyncActions.Add("MyAsyncAction", MyAsyncAction); //async
            _asyncActions.Add("ParamSetAction", ParamSetAction); //async
            _asyncActions.Add("CollectCustomFields", CollectCustomFields); //async

            //Register your conditions in _conditions and _asyncConditions dictionaries
            _conditions.Add("MyCondition", MyCondition); //sync
            _asyncConditions.Add("MyAsyncCondition", MyAsyncCondition); //async
        }

        private void MyAction(ProcessInstance processInstance, WorkflowRuntime runtime,
            string actionParameter)
        {
            //Execute your synchronous code here
        }

        private async Task ParamSetAction(ProcessInstance processInstance, WorkflowRuntime runtime, string actionParameter, CancellationToken token)
        {
            using (var httpClient = new HttpClient())
            {
                try
                {
                    string stringParameter = processInstance.GetParameter<string>("RequestorName");
                    string tenantParameter = processInstance.GetParameter<string>("TenantId");

                    var document = processInstance.GetParameter<DocumentModel1>("DocumentModel");
                    // Define the REST API URL
                    string url = $"https://localhost:7041/ParamSet/name?name={stringParameter}1{tenantParameter}?authorId={document?.AuthorId}";

                    // Define the payload (if needed)
                    var payload = new
                    {
                        ProcessId = processInstance.ProcessId,
                        Parameter = actionParameter
                    };

                    // Serialize the payload to JSON
                    var jsonPayload = System.Text.Json.JsonSerializer.Serialize(payload);

                    // Create the HTTP content
                    var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                    // Make the POST request
                    HttpResponseMessage response = await httpClient.PostAsync(url, content);

                    // Ensure the response is successful
                    response.EnsureSuccessStatusCode();

                    // Optionally, log or process the response
                    string responseContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"API Response: {responseContent}");
                }
                catch (Exception ex)
                {
                    // Handle exceptions (e.g., log errors)
                    Console.WriteLine($"Error calling REST API: {ex.Message}");
                    throw;
                }
            }
        }

        private async Task MyAsyncAction(ProcessInstance processInstance, WorkflowRuntime runtime, string actionParameter, CancellationToken token)
        {
            //Execute your asynchronous code here. You can use await in your code. var random = new Random();
            var name = "user" + _random.Next(1, 999999);

            using (var httpClient = new HttpClient())
            {
                try
                {
                    // Define the REST API URL
                    string url = $"https://localhost:7041/Document/name?name={name}";

                    // Define the payload (if needed)
                    var payload = new
                    {
                        ProcessId = processInstance.ProcessId,
                        Parameter = actionParameter
                    };

                    // Serialize the payload to JSON
                    var jsonPayload = System.Text.Json.JsonSerializer.Serialize(payload);

                    // Create the HTTP content
                    var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                    // Make the POST request
                    HttpResponseMessage response = await httpClient.PostAsync(url, content);

                    // Ensure the response is successful
                    response.EnsureSuccessStatusCode();

                    // Optionally, log or process the response
                    string responseContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"API Response: {responseContent}");
                }
                catch (Exception ex)
                {
                    // Handle exceptions (e.g., log errors)
                    Console.WriteLine($"Error calling REST API: {ex.Message}");
                    throw;
                }
            }
        }

        private async Task CollectCustomFields(ProcessInstance processInstance, WorkflowRuntime runtime, string actionParameter, CancellationToken token)
        {
            var annotation = processInstance.CurrentActivity?.Annotations ?? new List<Annotation>();
            string tenantParameter = processInstance.GetParameter<string>("TenantId");

            if (!annotation.Any())
            {
                return;
            }

            string exeDir = AppContext.BaseDirectory;
            exeDir = Path.Combine(exeDir, "Collector");

            var info = new DirectoryInfo(exeDir);

            if (!info.Exists)
            {
                info.Create();
            }

            string filePath = Path.Combine(info.FullName, $"collection_{DateTime.Now:yyyyMMdd}.txt");

            if (!File.Exists(filePath))
            {
                File.Create(filePath).Dispose();
            }

            var record = new
            {
                ProcessId = processInstance.ProcessId,
                ActivityName = processInstance.CurrentActivity.Name,
                Annotation = annotation
            };

            // Serialize the payload to JSON
            var textToWrite = $"[{DateTime.UtcNow:O}] {System.Text.Json.JsonSerializer.Serialize(record)}";

            File.AppendAllText(filePath, textToWrite + Environment.NewLine);
        }


        private bool MyCondition(ProcessInstance processInstance, WorkflowRuntime runtime, string actionParameter)
        {
            //Execute your code here
            return false;
        }

        private async Task<bool> MyAsyncCondition(ProcessInstance processInstance, WorkflowRuntime runtime, string actionParameter, CancellationToken token)
        {
            //Execute your asynchronous code here. You can use await in your code.
            return false;
        }



        #region Implementation of IWorkflowActionProvider

        public void ExecuteAction(string name, ProcessInstance processInstance, WorkflowRuntime runtime,
            string actionParameter)
        {
            if (_actions.ContainsKey(name))
                _actions[name].Invoke(processInstance, runtime, actionParameter);
            else
                throw new NotImplementedException($"Action with name {name} isn't implemented");
        }

        public async Task ExecuteActionAsync(string name, ProcessInstance processInstance, WorkflowRuntime runtime, string actionParameter, CancellationToken token)
        {
            //token.ThrowIfCancellationRequested(); // You can use the transferred token at your discretion
            if (_asyncActions.ContainsKey(name))
                await _asyncActions[name].Invoke(processInstance, runtime, actionParameter, token).ConfigureAwait(false);
            else
                throw new NotImplementedException($"Async Action with name {name} isn't implemented");
        }

        public bool ExecuteCondition(string name, ProcessInstance processInstance, WorkflowRuntime runtime,
            string actionParameter)
        {
            if (_conditions.ContainsKey(name))
                return _conditions[name].Invoke(processInstance, runtime, actionParameter);

            throw new NotImplementedException($"Condition with name {name} isn't implemented");
        }

        public async Task<bool> ExecuteConditionAsync(string name, ProcessInstance processInstance, WorkflowRuntime runtime, string actionParameter, CancellationToken token)
        {
            //token.ThrowIfCancellationRequested(); // You can use the transferred token at your discretion
            if (_asyncConditions.ContainsKey(name))
                return await _asyncConditions[name].Invoke(processInstance, runtime, actionParameter, token).ConfigureAwait(false);

            throw new NotImplementedException($"Async Condition with name {name} isn't implemented");
        }

        public bool IsActionAsync(string name, string schemeCode)
        {
            return _asyncActions.ContainsKey(name);
        }

        public bool IsConditionAsync(string name, string schemeCode)
        {
            return _asyncConditions.ContainsKey(name);
        }

        public List<string> GetActions(string schemeCode, NamesSearchType namesSearchType)
        {
            return _actions.Keys.Union(_asyncActions.Keys).ToList();
        }

        public List<string> GetConditions(string schemeCode, NamesSearchType namesSearchType)
        {
            return _conditions.Keys.Union(_asyncConditions.Keys).ToList();
        }

        #endregion
    }
}

