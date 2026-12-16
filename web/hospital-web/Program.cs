using Core.Models;
using hospital_web;
using hospital_web.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using MudBlazor.Services;
using Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");

// HTTP: handler first, then the named client that carries the token
builder.Services.AddScoped<BearerTokenHandler>();
var apiUrl = builder.HostEnvironment.IsDevelopment()
    ? "http://localhost:5297/"   // use the port your API prints on startup
    : "https://hospital-api-ya93.onrender.com/";

builder.Services.AddHttpClient("AuthorizedClient", client =>
{
    client.BaseAddress = new Uri(apiUrl);
})
.AddHttpMessageHandler<BearerTokenHandler>();

builder.Services.AddScoped(sp =>
    sp.GetRequiredService<IHttpClientFactory>().CreateClient("AuthorizedClient"));

// Authorization and authentication state
builder.Services.AddAuthorizationCore();

// ONE provider instance, shared by every type that asks for it
builder.Services.AddScoped<CustomAuthenticationStateProvider>();
builder.Services.AddScoped<ICustomAuthenticationStateProvider>(
    sp => sp.GetRequiredService<CustomAuthenticationStateProvider>());
builder.Services.AddScoped<AuthenticationStateProvider>(
    sp => sp.GetRequiredService<CustomAuthenticationStateProvider>());

builder.Services.AddScoped<hospital_web.Services.IAuthService, hospital_web.Services.AuthService>();
builder.Services.AddScoped<RegisterModel>();

// App services
builder.Services.AddScoped<DoctorService>();
builder.Services.AddScoped<ReferenceDataService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<hospital_web.Services.PatientService>();
builder.Services.AddMudServices();

await builder.Build().RunAsync();