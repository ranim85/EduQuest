using EduQuest.Web;
using EduQuest.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// WebAssembly runs a single user per browser tab: singletons are the natural lifetime here.
builder.Services.AddSingleton(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddSingleton<BrowserStorage>();
builder.Services.AddSingleton<AuthSession>();
builder.Services.AddSingleton<ApiClient>();
builder.Services.AddSingleton<GameAudio>();
builder.Services.AddSingleton<WorldInterop>();
builder.Services.AddSingleton<ToastService>();
builder.Services.AddSingleton<Localizer>();
builder.Services.AddSingleton<UiPreferences>();
builder.Services.AddSingleton(sp => new LiveFeed(sp.GetRequiredService<AuthSession>(), new Uri(builder.HostEnvironment.BaseAddress)));

var host = builder.Build();
await host.Services.GetRequiredService<AuthSession>().LoadAsync();
var localizer = host.Services.GetRequiredService<Localizer>();
await localizer.LoadAsync();
await host.Services.GetRequiredService<UiPreferences>().ApplyLanguageAsync(localizer.Lang);
await host.RunAsync();
