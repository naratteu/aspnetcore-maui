using System.Net;
using System.Security.Cryptography.X509Certificates;
using MauiApp.Web.Hubs;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MauiApp.Web;

public class WebAppHostProgram
{
    public static async Task<WebApplication> CreateWebApp(int httpPort, int httpsPort, string applicationName,MessageDispatcher messageDispatcher, CallbackLoggerProvider loggerProvider)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = applicationName
        });
        builder.WebHost.ConfigureKestrel((context, serverOptions) =>
        {
            serverOptions.Listen(IPAddress.Loopback, httpPort);
        });

        // SignalR
        builder.Services.AddSignalR();
        builder.Services.AddRazorComponents().AddInteractiveServerComponents();

        builder.Services.AddMvc().AddApplicationPart(typeof(WebAppHostProgram).Assembly);

        // Auth
        builder.Services.AddAuthentication().AddBearerToken(IdentityConstants.BearerScheme);
        builder.Services.AddAuthorizationBuilder();
        builder.Services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase("AppDb"));
        builder.Services.AddIdentityCore<MyUser>()
                        .AddEntityFrameworkStores<AppDbContext>()
                        .AddApiEndpoints();

#if DEBUG
        builder.Logging.AddDebug();
#endif
        builder.Logging.AddProvider(loggerProvider);
        builder.Logging.SetMinimumLevel(LogLevel.Information);

        builder.Services.AddSingleton(messageDispatcher);

        var app = builder.Build();

        app.MapHub<ChatHub>("/chathub");

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error");
        }
        var embed = new Microsoft.Extensions.FileProviders.ManifestEmbeddedFileProvider(System.Reflection.Assembly.GetExecutingAssembly(), "wwwroot");
        app.UseDefaultFiles(options: new() { FileProvider = embed });
        app.UseStaticFiles(options: new() { FileProvider = embed });

        app.UseRouting();

        app.UseAuthorization();
        app.UseHttpsRedirection();
        app.UseAntiforgery();

        var api = app.MapGroup("/api");
        api.MapIdentityApi<MyUser>();
        api.MapClientApi();

        //app.UseWelcomePage();

        app.MapRazorComponents<BlazorApp.Components.App>().AddInteractiveServerRenderMode();
        app.MapControllers();
        
        await Auth.InitializeTestUserAsync(app.Services);

        return app;
    }
}
