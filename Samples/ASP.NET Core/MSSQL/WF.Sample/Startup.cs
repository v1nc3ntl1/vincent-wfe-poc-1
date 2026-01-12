using Autofac;
using Autofac.Configuration;
using Autofac.Core;
using Autofac.Extensions.DependencyInjection;
using AutoMapper;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OptimaJet.Workflow.Core.Runtime;
using System;
using WF.Sample.Business.Workflow;
using WF.Sample.ServiceLocation;

namespace WF.Sample
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public IContainer Container { get; private set; }

        public WorkflowRuntime Runtime { get; private set; }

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

            // Create the container builder.
            var builder = new ContainerBuilder();

            builder.Populate(services);

            var config = new ConfigurationBuilder();
            config.AddJsonFile("autofac.json");
            var module = new ConfigurationModule(config.Build());

            builder.RegisterInstance(Configuration);

            builder.RegisterModule(module);

            builder.Register(ctx =>
            {
                var dataServiceProvider = new DataServiceProvider(Container);

                return new ActionProvider(dataServiceProvider);
            })
            .As<IWorkflowActionProvider>()
            .InstancePerLifetimeScope();

            Container = builder.Build();

            // Create the IServiceProvider based on the container.
            return new AutofacServiceProvider(Container);
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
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

            app.UseRouting();
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Document}/{action=Index}/{id?}");

                // Map API controllers
                endpoints.MapControllers();
            });

            Runtime = WorkflowInit.Create(new DataServiceProvider(Container));
        }
    }
}
