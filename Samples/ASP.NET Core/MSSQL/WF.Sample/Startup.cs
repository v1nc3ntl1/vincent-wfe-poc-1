using Autofac;
using Autofac.Configuration;
using Autofac.Core;
using Autofac.Extensions.DependencyInjection;
using AutoMapper;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Formatters.Xml;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using OptimaJet.Workflow.Api;
using OptimaJet.Workflow.Api.Mssql;
using OptimaJet.Workflow.Api.Options;
using OptimaJet.Workflow.Core;
using OptimaJet.Workflow.Core.Runtime;
using Swashbuckle.AspNetCore.SwaggerGen;
using System;
using System.Collections.Generic;
using System.Linq;
using WF.Sample.Business.DataAccess;
using WF.Sample.Business.Tenant;
using WF.Sample.Business.Workflow;
using WF.Sample.Helpers;
using WF.Sample.Middleware;
using WF.Sample.MsSql;
using WF.Sample.MsSql.Implementation;
using WF.Sample.ServiceLocation;

namespace WF.Sample
{
    public class Startup
    {
        private ILogger<Startup> _logger;
        
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public IContainer Container { get; private set; }

        public WorkflowRuntime Runtime { get; private set; }

        private List<WorkflowTenantCreationOptions> workflowTenantCreationOptions { get; set; } = new List<WorkflowTenantCreationOptions>();

        // This method gets called by the runtime. Use this method to add services to the container.
        public IServiceProvider ConfigureServices(IServiceCollection services)
        {
            services.AddHttpContextAccessor();
            services.AddAutoMapper();

            services.AddControllersWithViews().AddRazorRuntimeCompilation();

            // Add CORS services
            services.AddCors(options =>
            {
                options.AddPolicy("AllowAppA", policy =>
                    policy.WithOrigins("http://applicationa")
                          .WithOrigins("http://applicationa/templates")
                          .AllowAnyMethod()
                          .AllowAnyHeader());
            });

            // Configure WorkflowApiCoreOptions from appsettings.json
            services.Configure<OptimaJet.Workflow.Api.Options.WorkflowApiCoreOptions>(
                Configuration.GetSection("WorkflowApiCoreOptions"));

            services.AddWorkflowApiCore();
            services.AddWorkflowApiMssql();

            // Create tenant options FIRST (callbacks will be executed later when runtime starts)
            workflowTenantCreationOptions = CreateTenantOptions();
            
            // Add tenants to services BEFORE populating into Autofac
            services.AddWorkflowTenants(workflowTenantCreationOptions);

            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(SetupSwaggerGen);

            // Create the container builder.
            var builder = new ContainerBuilder();

            // Populate services into Autofac AFTER adding all services
            builder.Populate(services);

            var config = new ConfigurationBuilder();
            config.AddJsonFile("autofac.json");
            var module = new ConfigurationModule(config.Build());

            builder.RegisterInstance(Configuration);

            builder.RegisterModule(module);

            // Register the Autofac container itself
            builder.Register(ctx => Container).As<IContainer>().SingleInstance();

            // Register DataServiceProvider
            builder.RegisterType<DataServiceProvider>()
                   .As<IDataServiceProvider>()
                   .InstancePerLifetimeScope();

            builder.RegisterType<PersistenceProviderContainer>()
                .As< IPersistenceProviderContainer >()
                .InstancePerLifetimeScope();
            ConfigureContainer(builder);

            // Build the container
            Container = builder.Build();

            // Set DataServiceProvider AFTER container is built
            // The ConfigureWorkflowRuntime callbacks will be executed later when runtime actually starts
            var dataServiceProvider = new DataServiceProvider(Container);
            WorkflowInit.DataServiceProvider = dataServiceProvider;

            // Create the IServiceProvider based on the container.
            return new AutofacServiceProvider(Container);
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, ILogger<Startup> logger)
        {
            _logger = logger;
            
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles(new StaticFileOptions
            {
                OnPrepareResponse = ctx =>
                {
                    ctx.Context.Response.Headers["Access-Control-Allow-Origin"] = "http://applicationa";
                    ctx.Context.Response.Headers["Access-Control-Allow-Headers"] = "*";
                    ctx.Context.Response.Headers["Access-Control-Allow-Methods"] = "*";
                }
            });

            app.UseCookiePolicy();

            // Enable CORS
            app.UseCors("AllowAppA");

            app.UseMiddleware<TenantHeaderMiddleware>();

            app.UseRouting();

            app.UseEndpoints(endpoints =>
            { 
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Document}/{action=Index}/{id?}");

                // Map Workflow API endpoints - call it here with IEndpointRouteBuilder
                endpoints.MapWorkflowApi();

                // Map API controllers
                endpoints.MapControllers();

                // Debug: Log all registered endpoints
                var endpointDataSource = endpoints.DataSources;
                foreach (var dataSource in endpointDataSource)
                {
                    foreach (var endpoint in dataSource.Endpoints)
                    {
                        _logger.LogInformation($"Endpoint: {endpoint.DisplayName}");
                    }
                }
            });

            workflowTenantCreationOptions.ToList().ForEach(options =>
            {
                _logger.LogInformation($"Workflow tenant registered: {string.Join(", ", options.TenantIds)}");
            });
            
            Runtime = WorkflowInit.Create(new DataServiceProvider(Container), TenantHelper.GetAllTenantConfig(Configuration));

            // Configure Swagger
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "Workflow Engine API v1");
                options.RoutePrefix = "swagger";
                options.DocumentTitle = "Workflow Engine API";
                options.DefaultModelsExpandDepth(-1);
                options.DisplayRequestDuration();
            });
        }

        public void ConfigureContainer(ContainerBuilder builder)
        {
            // Register MultiTenantRuntimeManager as singleton
            builder.Register(ctx =>
            {
                var dataServiceProvider = ctx.Resolve<IDataServiceProvider>();
                var workflowProviderFactory = ctx.Resolve<IWorkflowProviderFactory>(); // Resolve the factory here

                var tenantConfigs = TenantHelper.GetAllTenantConfig(Configuration);
                return new MultiTenantRuntimeManager(dataServiceProvider, tenantConfigs, workflowProviderFactory);
            })
            .AsSelf()
            .SingleInstance(); // Important: Singleton to keep runtimes alive
        }

        private List<WorkflowTenantCreationOptions> CreateTenantOptions()
        {
            var tenantConfigs = TenantHelper.GetAllTenantConfig(Configuration);
            var output =  tenantConfigs.Select(tenantConfig =>
            {
                var connectionString = tenantConfig.ConnectionString;

                return new WorkflowTenantCreationOptions
                {
                    TenantIds = [tenantConfig.Name],
                    ConnectionString = connectionString,
                    WorkflowRuntimeCreationOptions = new WorkflowRuntimeCreationOptions()
                    {
                        // You can build WorkflowRuntime here using fluent API.
                        ConfigureWorkflowRuntime = runtime =>
                        {
                            // For background timers processing, single server mode is needed.
                            WorkflowInit.ConfigureWorkflowRuntime(runtime);
                        }
                    }
                };
            });
            return output.ToList();
        }

        private void SetupSwaggerGen(SwaggerGenOptions options)
        {
            options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
            {
                Title = "Workflow Engine API",
                Version = "1.0",
                Description = "A Workflow Engine Web API",
            });
        }

    }
}
