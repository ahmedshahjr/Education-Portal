using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace EducationPortal.Web.AcceptanceTests.Seeding;

/// <summary>
/// Creates a school with a teacher through the API, the same way an administrator would, so a scenario starts from a known
/// state. Calls go to the Web API with the school's host name in the Host header, which is how the server picks the school.
/// Antiforgery: each unsafe request sends the request token in X-XSRF-TOKEN, read from the cookie set by the last response.
/// </summary>
public static class SchoolSeeder
{
    public const string MasterAdministratorEmail = "administrator@localhost";
    public const string MasterAdministratorPassword = "Local-Dev-Only-2026!";
    public const string UnitedArabEmiratesName = "United Arab Emirates";
    public const string AdministratorPassword = "Navigation-Owner-Scenario-2026!";
    public const string TeacherPassword = "Navigation-Staff-Scenario-2026!";
    public const string TeacherNewPassword = "Navigation-Staff-Changed-2026!";

    public sealed record SeededSchool(string Domain, string TeacherEmail, string AdministratorEmail, string AdministratorPassword);

    /// <summary>Creates a UAE school with its administrator, a campus, the built-in roles and a teacher holding the Teacher role.</summary>
    /// <param name="withHrPayroll">Subscribes the school to the paid HR &amp; Payroll module (EDP-54 exits need it).</param>
    /// <param name="withAttendance">Subscribes the school to the paid Attendance module (My teaching day's register card needs it).</param>
    /// <param name="withFees">Subscribes the school to the paid Fees module (the counter and fee invoices need it).</param>
    public static async Task<SeededSchool> CreateSchoolWithTeacherAsync(bool withHrPayroll = false, bool withAttendance = false, bool withFees = false)
    {
        var suffix = Guid.NewGuid().ToString("N")[..10];
        var domain = $"nav-{suffix}.localhost";
        var adminEmail = $"admin@{domain}";
        var teacherEmail = $"teacher@{domain}";
        var webApi = AspireSetup.App.GetEndpoint(Services.WebApi);

        using (var master = new SchoolClient(webApi, "localhost"))
        {
            await master.LoginAsync(MasterAdministratorEmail, MasterAdministratorPassword);
            var countryId = await master.FindCountryIdAsync(UnitedArabEmiratesName);
            var schoolId = await master.PostAsync("/api/Schools", new
            {
                name = $"Navigation School {suffix}",
                domain,
                countryId,
                administratorEmail = adminEmail,
                administratorPassword = AdministratorPassword,
            });

            var paidModules = new List<string>();
            if (withHrPayroll)
            {
                paidModules.Add("HrPayroll");
            }

            if (withAttendance)
            {
                paidModules.Add("Attendance");
            }

            if (withFees)
            {
                paidModules.Add("Fees");
            }

            if (paidModules.Count > 0)
            {
                await master.PostAsync($"/api/Schools/{schoolId}/subscription", new
                {
                    planCode = (string?)null,
                    modules = paidModules,
                    billingCycle = "Yearly",
                    trialDays = 0,
                });
            }
        }

        using var school = new SchoolClient(webApi, domain);
        await school.LoginAsync(adminEmail, AdministratorPassword);
        await school.PostAsync("/api/Users/me/password", new { currentPassword = AdministratorPassword, newPassword = AdministratorNewPassword(suffix) });

        await school.LoginAsync(adminEmail, AdministratorNewPassword(suffix));
        var (stateId, cityId) = await school.FirstUaeLocationAsync();
        var campusId = await school.PostAsync("/api/Campuses", new
        {
            name = "Main Campus",
            genderPolicy = "CoEducation",
            details = new
            {
                address = "Main Street 1",
                stateId,
                cityId,
                postalCode = "00000",
                phones = new[] { "+971501234567" },
                schoolNumber = $"NAV-{suffix}",
                shortName = "Main",
                latitude = 24.4539,
                longitude = 54.3773,
            },
        });

        await school.PostAsync("/api/SchoolRoles/built-in", new { });
        var teacherRoleId = await school.FindRoleIdAsync("Teacher");
        var teacherId = await school.PostAsync("/api/UserDetails", new
        {
            firstName = "Tara",
            lastName = "Teacher",
            userType = "Teacher",
            email = teacherEmail,
            oneTimePassword = TeacherPassword,
        });
        await school.PutAsync($"/api/UserDetails/{teacherId}/campuses", new { campusIds = new[] { campusId } });
        await school.PutAsync($"/api/UserDetails/{teacherId}/roles", new { roleIds = new[] { teacherRoleId } });

        // The teacher's one-time password is replaced before the scenario signs in, as a teacher would do.
        using (var teacher = new SchoolClient(webApi, domain))
        {
            await teacher.LoginAsync(teacherEmail, TeacherPassword);
            await teacher.PostAsync("/api/Users/me/password", new { currentPassword = TeacherPassword, newPassword = TeacherNewPassword });
        }

        return new SeededSchool(domain, teacherEmail, adminEmail, AdministratorNewPassword(suffix));
    }

    /// <summary>Creates a UAE school with its administrator, a teacher and one open class (Class 1, 2026-27) at its campus, for the homeroom scenario.</summary>
    public static async Task<SeededSchool> CreateSchoolWithClassAndTeacherAsync()
    {
        var school = await CreateSchoolWithTeacherAsync();
        var webApi = AspireSetup.App.GetEndpoint(Services.WebApi);
        using var admin = new SchoolClient(webApi, school.Domain);
        await admin.LoginAsync(school.AdministratorEmail, school.AdministratorPassword);
        await admin.PostAsync("/api/ClassOfferings", new
        {
            campusId = await admin.FirstCampusIdAsync(),
            level = "Class1",
            academicYear = "2026-27",
            monthlyFee = 1000,
            admissionFee = (decimal?)null,
            currencyCode = "AED",
            seatsTotal = 30,
            seatsAvailable = 30,
            status = "Open",
            showFee = true,
        });
        return school;
    }

    private static string AdministratorNewPassword(string suffix) => $"Navigation-Owner-Changed-{suffix}-2026!";

    /// <summary>
    /// Gives a school, created with <c>withFees</c>, one student with a billed invoice of 1000 for April 2026 at its first campus:
    /// a fee head, a schedule for Class 1, the admission, the campus assignment and the bulk billing, all through the API as the
    /// school administrator would do them.
    /// </summary>
    public static async Task SeedOpenFeeInvoiceAsync(SeededSchool school)
    {
        var webApi = AspireSetup.App.GetEndpoint(Services.WebApi);
        using var admin = new SchoolClient(webApi, school.Domain);
        await admin.LoginAsync(school.AdministratorEmail, school.AdministratorPassword);

        var campusId = await admin.FirstCampusIdAsync();
        var feeHeadId = await admin.PostAsync("/api/FeeHeads", new { code = "TUITION", name = "Tuition", taxClassification = "ZeroRated" });
        await admin.PostAsync("/api/FeeSchedules", new
        {
            campusId,
            academicYear = "2026-27",
            level = "Class1",
            feeHeadId,
            amount = 1000,
            dueDay = 5,
            lateFeePerDay = 2,
            lateFeeCap = 50,
            siblingDiscountPercent = 0,
        });
        var studentId = await admin.PostAsync("/api/StudentAdmissions", new
        {
            firstName = "Sara",
            lastName = "Student",
            dateOfBirth = "2015-04-01",
            gender = "Female",
            fatherName = "Test Father",
            nationality = "Emirati",
            address = "1 Test Road",
            city = "Dubai",
            classApplied = "Class 1",
            guardianPhone = "+971501234568",
            admissionDate = "2026-03-01",
        });
        await admin.PutAsync($"/api/UserDetails/{studentId}/campuses", new { campusIds = new[] { campusId } });
        await admin.PostAsync("/api/FeeInvoices/bill", new { campusId, academicYear = "2026-27", billingPeriod = "2026-04" });
    }

    /// <summary>The second account of a concession scenario and the campus the concession is kept on.</summary>
    public sealed record ConcessionApprover(string Email, string Password, string CampusName);

    private const string PrincipalPassword = "Concession-Approver-Scenario-2026!";
    private const string PrincipalNewPassword = "Concession-Approver-Changed-2026!";

    /// <summary>
    /// Gives a school (its free trial includes Fees) one student with a pending 10% concession that the school administrator
    /// proposed, and a second account holding the Principal role at the campus, which may approve it (EDP-40). The concession
    /// started a month ago, so it can be revoked today once approved.
    /// </summary>
    public static async Task<ConcessionApprover> SeedPendingConcessionAsync(SeededSchool school)
    {
        var webApi = AspireSetup.App.GetEndpoint(Services.WebApi);
        using var admin = new SchoolClient(webApi, school.Domain);
        await admin.LoginAsync(school.AdministratorEmail, school.AdministratorPassword);

        var (campusId, campusName) = await admin.FirstCampusAsync();
        var studentId = await admin.PostAsync("/api/StudentAdmissions", new
        {
            firstName = "Sara",
            lastName = "Student",
            dateOfBirth = "2015-04-01",
            gender = "Female",
            fatherName = "Test Father",
            nationality = "Emirati",
            address = "1 Test Road",
            city = "Dubai",
            classApplied = "Class 1",
            guardianPhone = "+971501234568",
            admissionDate = "2026-03-01",
        });
        await admin.PutAsync($"/api/UserDetails/{studentId}/campuses", new { campusIds = new[] { campusId } });

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await admin.PostAsync("/api/FeeConcessions", new
        {
            studentId,
            campusId,
            kind = "Merit",
            discountType = "Percent",
            value = 10,
            validFrom = today.AddDays(-30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            validTo = today.AddDays(300).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            academicYear = "2026-27",
            reason = "Merit list",
        });

        var email = $"principal@{school.Domain}";
        var roleId = await admin.FindRoleIdAsync("Principal");
        var principalId = await admin.PostAsync("/api/UserDetails", new
        {
            firstName = "Priya",
            lastName = "Principal",
            userType = "Principal",
            email,
            oneTimePassword = PrincipalPassword,
        });
        await admin.PutAsync($"/api/UserDetails/{principalId}/campuses", new { campusIds = new[] { campusId } });
        await admin.PutAsync($"/api/UserDetails/{principalId}/roles", new { roleIds = new[] { roleId } });

        using var principal = new SchoolClient(webApi, school.Domain);
        await principal.LoginAsync(email, PrincipalPassword);
        await principal.PostAsync("/api/Users/me/password", new { currentPassword = PrincipalPassword, newPassword = PrincipalNewPassword });
        return new ConcessionApprover(email, PrincipalNewPassword, campusName);
    }

    /// <summary>A cookie-keeping client for one host name (the school's domain or the master tenant's domain).</summary>
    private sealed class SchoolClient : IDisposable
    {
        private readonly Uri _baseUri;
        private readonly string _hostHeader;
        private readonly CookieContainer _cookies = new();
        private readonly HttpClient _http;

        public SchoolClient(Uri webApi, string host)
        {
            _baseUri = webApi;
            _hostHeader = host;
            // Certificates are validated as usual (SEC-CRYPTO-03): the test host must trust its own endpoint.
            var handler = new HttpClientHandler
            {
                CookieContainer = _cookies,
                UseCookies = true,
            };
            _http = new HttpClient(handler) { BaseAddress = webApi };
        }

        public async Task LoginAsync(string email, string password)
        {
            await SendAsync(HttpMethod.Get, "/api/Users/me", null, allowFailure: true);
            await PostAsync("/api/Users/login", new { identifier = email, password });
        }

        public async Task<string> FindCountryIdAsync(string name)
        {
            var json = await SendAsync(HttpMethod.Get, "/api/Countries", null);
            var countries = json is JsonArray ? json.AsArray() : json!["items"]!.AsArray();
            return countries.Single(c => string.Equals(c!["name"]!.GetValue<string>(), name, StringComparison.OrdinalIgnoreCase))!["id"]!.GetValue<string>();
        }

        public async Task<(string StateId, string CityId)> FirstUaeLocationAsync()
        {
            var countryId = (await FindUaeCountryIdAsync());
            var states = await SendAsync(HttpMethod.Get, $"/api/Locations/countries/{countryId}/states", null);
            var stateList = states is JsonArray ? states.AsArray() : states!["items"]!.AsArray();
            var stateId = stateList[0]!["id"]!.GetValue<string>();
            var cities = await SendAsync(HttpMethod.Get, $"/api/Locations/states/{stateId}/cities", null);
            var cityList = cities is JsonArray ? cities.AsArray() : cities!["items"]!.AsArray();
            return (stateId, cityList[0]!["id"]!.GetValue<string>());
        }

        /// <summary>The country list a school may read; <c>/api/Countries</c> is the master tenant's alone.</summary>
        private async Task<string> FindUaeCountryIdAsync()
        {
            var countries = (await SendAsync(HttpMethod.Get, "/api/Locations/countries", null))!.AsArray();
            return countries.Single(c => string.Equals(c!["name"]!.GetValue<string>(), UnitedArabEmiratesName, StringComparison.OrdinalIgnoreCase))!["id"]!.GetValue<string>();
        }

        public async Task<string> FirstCampusIdAsync() => (await FirstCampusAsync()).Id;

        public async Task<(string Id, string Name)> FirstCampusAsync()
        {
            var json = await SendAsync(HttpMethod.Get, "/api/Campuses", null);
            var campuses = json is JsonArray ? json.AsArray() : json!["items"]!.AsArray();
            return (campuses[0]!["id"]!.GetValue<string>(), campuses[0]!["name"]!.GetValue<string>());
        }

        public async Task<string> FindRoleIdAsync(string name)
        {
            var json = await SendAsync(HttpMethod.Get, "/api/SchoolRoles", null);
            var roles = json is JsonArray ? json.AsArray() : json!["items"]!.AsArray();
            return roles.Single(r => string.Equals(r!["name"]!.GetValue<string>(), name, StringComparison.Ordinal))!["id"]!.GetValue<string>();
        }

        /// <summary>Sends an unsafe request and returns the id or body the API answers with, as a string when it is a bare id.</summary>
        public async Task<string> PostAsync(string path, object body)
        {
            var json = await SendAsync(HttpMethod.Post, path, body);
            return json is JsonValue ? json.GetValue<string>() : json?.ToJsonString() ?? string.Empty;
        }

        public Task PutAsync(string path, object body) => SendAsync(HttpMethod.Put, path, body);

        private async Task<JsonNode?> SendAsync(HttpMethod method, string path, object? body, bool allowFailure = false)
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Host = _hostHeader;
            if (method != HttpMethod.Get)
            {
                // Refresh the request token first: it can change after sign-in.
                await SendRawAsync(HttpMethod.Get, "/api/Users/me", null, allowFailure: true);
                request.Headers.Add("X-XSRF-TOKEN", RequestToken());
            }
            if (body is not null)
            {
                request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            }

            using var response = await _http.SendAsync(request);
            var text = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode && !allowFailure)
            {
                throw new InvalidOperationException($"{method} {path} failed with {(int)response.StatusCode}: {text}");
            }
            return string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text);
        }

        private async Task SendRawAsync(HttpMethod method, string path, object? body, bool allowFailure)
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Host = _hostHeader;
            using var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode && !allowFailure)
            {
                throw new InvalidOperationException($"{method} {path} failed with {(int)response.StatusCode}");
            }
        }

        private string RequestToken()
        {
            var cookie = _cookies.GetCookies(_baseUri).Cast<System.Net.Cookie>().SingleOrDefault(c => c.Name == "__Host-XSRF-TOKEN");
            return cookie?.Value ?? throw new InvalidOperationException("The antiforgery request token cookie is missing.");
        }

        public void Dispose() => _http.Dispose();
    }
}
