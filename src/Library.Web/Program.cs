using Library.Domain.Access;
using Library.Web;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddSingleton<LibraryApp>();
builder.Services.AddSingleton<ICredentialVerifier, Pbkdf2CredentialVerifier>();
builder.Services.AddSingleton<StaffAccess>();

await builder.Build().RunAsync();
