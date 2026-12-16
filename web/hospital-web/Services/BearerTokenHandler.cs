using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Services;
using System.Net.Http.Headers;

namespace hospital_web.Services
{
    public class BearerTokenHandler : DelegatingHandler
    {
        private readonly IJSRuntime _jsRuntime;
        private readonly NavigationManager _navigationManager;
        private readonly IServiceProvider _services;

        // No IAuthService here: asking for it in the constructor creates the loop
        public BearerTokenHandler(IJSRuntime jsRuntime, NavigationManager navigationManager, IServiceProvider services)
        {
            _jsRuntime = jsRuntime;
            _navigationManager = navigationManager;
            _services = services;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var token = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", cancellationToken, "authToken");
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            var response = await base.SendAsync(request, cancellationToken);

            // A 401 on the login or register call just means wrong credentials, so leave those alone
            var path = request.RequestUri?.AbsolutePath ?? "";
            var isAuthCall = path.EndsWith("/auth/login", StringComparison.OrdinalIgnoreCase)
                          || path.EndsWith("/auth/register", StringComparison.OrdinalIgnoreCase);

            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized && !isAuthCall)
            {
                await HandleUnauthorizedAsync();
            }

            return response;
        }

        private async Task HandleUnauthorizedAsync()
        {
            // Fetched only now, when a request has already been made
            var auth = _services.GetRequiredService<IAuthService>();
            await auth.RemoveTokenAsync();

            // Tell the UI the user is logged out (use whatever your provider's method is called)
            if (_services.GetRequiredService<AuthenticationStateProvider>() is CustomAuthenticationStateProvider provider)
            {
                provider.NotifyUserLogout();
            }

            if (!_navigationManager.Uri.Contains("/login", StringComparison.OrdinalIgnoreCase))
            {
                _navigationManager.NavigateTo("/login");
            }
        }
    }
}