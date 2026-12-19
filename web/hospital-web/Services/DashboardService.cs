using Core.Models;
using System.Net.Http.Json;
using System.Linq;
using System.Threading.Tasks;
namespace hospital_web.Services
{
  
public class DashboardService
{
        private readonly HttpClient _httpClient;
        private readonly IHttpClientFactory _httpClientFactory;

        public DashboardService(IHttpClientFactory httpClientFactory)
        {
          _httpClient = httpClientFactory.CreateClient("AuthorizedClient");

        }
     
        // Uses _httpClient (AuthorizedClient) so the base address is set by
        // Program.cs — localhost in development, Render in production.
        public async Task<List<Appointment>> GetAppointmentsAsync(DateTime start, DateTime end,
            string? doctorId = null, string? departmentId = null)
        {
            var url = BuildAppointmentsUrl(start, end, doctorId, departmentId);
            var response = await _httpClient.GetFromJsonAsync<List<Appointment>>(url);
            return response ?? new List<Appointment>();
        }

        public async Task<int> GetTodayAppointmentsCountAsync(string? doctorId = null, string? deptId = null)
        {
            var today = DateTime.Today;
            var appointments = await GetAppointmentsAsync(today, today.AddDays(1), doctorId, deptId);
            return appointments.Count;
        }

        public async Task<int> GetUpcomingAppointmentsCountAsync(int days = 7)
        {
            var start = DateTime.Today;
            var end = start.AddDays(days);
            var appointments = await GetAppointmentsAsync(start, end);
            return appointments.Count;
        }

        // Builds a relative URL so the base address from AuthorizedClient applies.
        private static string BuildAppointmentsUrl(DateTime start, DateTime end, string? doctorId, string? deptId)
        {
            var url = $"api/Appointment?start={Uri.EscapeDataString(start.ToString("o"))}" +
                      $"&end={Uri.EscapeDataString(end.ToString("o"))}";

            if (!string.IsNullOrEmpty(doctorId)) url += $"&doctorId={Uri.EscapeDataString(doctorId)}";
            if (!string.IsNullOrEmpty(deptId))   url += $"&departmentId={Uri.EscapeDataString(deptId)}";

            return url;
        }

        public async Task<int> GetTotalPatientsCountAsync()
        {
            var response = await _httpClient.GetFromJsonAsync<CountResponse>("api/Patient/count");
            return response?.Count ?? 0;
        }

        public async Task<int> GetTodayAppointmentsCountAsync()
        {
            var response = await _httpClient.GetFromJsonAsync<CountResponse>("api/Appointment/get-todays-count");
            return response?.Count ?? 0;
        }

        public async Task<int> GetActiveDoctorsCountAsync()
        {
            var response = await _httpClient.GetFromJsonAsync<CountResponse>("api/Doctor/count");
            return response?.Count ?? 0;
        }

        public async Task<int> GetPendingAppointmentsCountAsync()
        {
            var response = await _httpClient.GetFromJsonAsync<CountResponse>("api/Appointment/get-pending");
            return response?.Count ?? 0;
        }

        //Lists

        public async Task<List<Appointment>> GetTodayAppointmentsAsync()
        {
            var response = await _httpClient.GetFromJsonAsync<DataResponse<Appointment>>("api/Appointment/get-todays-list");
            return response?.Data ?? new List<Appointment>();
        }

    }
}
