using EPiServer.Cms.Shell;
using EPiServer.Cms.UI.AspNetIdentity;
using EPiServer.Framework.Hosting;
using EPiServer.Scheduler;
using EPiServer.ServiceLocation;
using EPiServer.Web.Hosting;
using EPiServer.Web.Routing;
using InspectInIndex.Sample.Business.Catalog;
using InspectInIndex.Sample.Extensions;
using Krlbr.InspectInIndex;
using Mediachase.Commerce.Anonymous;

namespace InspectInIndex.Sample;

public class Startup
{
    private readonly IWebHostEnvironment _webHostingEnvironment;

    public Startup(IWebHostEnvironment webHostingEnvironment)
    {
        _webHostingEnvironment = webHostingEnvironment;
    }

    public void ConfigureServices(IServiceCollection services)
    {
        if (_webHostingEnvironment.IsDevelopment())
        {
            AppDomain.CurrentDomain.SetData("DataDirectory", Path.Combine(_webHostingEnvironment.ContentRootPath, "App_Data"));

            services.Configure<SchedulerOptions>(options => options.Enabled = false);
        }

        // AddCommerce also adds the CMS (AddCms).
        services
            .AddCmsAspNetIdentity<ApplicationUser>()
            .AddCommerce()
            .AddFind()
            .AddAlloy()
            .AddAdminUserRegistration()
            .AddEmbeddedLocalization<Startup>();

        // The add-on under test.
        services.AddInspectInIndex();
        ServeInspectInIndexFromSource(services);

        // After AddCommerce, so on a new database the catalog is created after the Alloy content import.
        services.AddSampleCatalog();

        // Required by Wangkanai.Detection
        services.AddDetection();

        services.AddSession(options =>
        {
            options.IdleTimeout = TimeSpan.FromSeconds(10);
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
        });
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        // Required by Wangkanai.Detection
        app.UseDetection();
        app.UseSession();

        // Required by Commerce
        app.UseAnonymousId();

        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapContent();
        });
    }

    // The package ships module.config and ClientResources in a zip under modules/_protected.
    // Here the module is served from the add-on's source folder instead, so a change to its
    // scripts shows after a browser refresh, without a rebuild.
    private void ServeInspectInIndexFromSource(IServiceCollection services)
    {
        var sourcePath = Path.GetFullPath(Path.Combine(_webHostingEnvironment.ContentRootPath, "..", "src"));
        services.Configure<CompositeFileProviderOptions>(options =>
            options.BasePathFileProviders.Add(
                new MappingPhysicalFileProvider("/EPiServer/" + Constants.ModuleName, string.Empty, sourcePath)));
    }
}
