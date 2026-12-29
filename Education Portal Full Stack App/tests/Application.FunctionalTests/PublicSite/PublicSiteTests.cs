using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.PublicSite;

/// <summary>
/// The public microsite and its "Apply now" form (EDP-73). A visitor is anonymous and sees only a published page of the
/// school on the request's domain. A draft or another school's page is 404, and an enquiry is refused without consent,
/// for another school's campus, or while the page is a draft.
/// </summary>
public class PublicSiteTests : TestBase
{
    private const string SchoolDomain = "public-one.localhost";
    private const string OtherSchoolDomain = "public-two.localhost";
    private const string AdminEmail = "admin@public-one.local";
    private const string Phone = "+92 21 1234567";

    [Test]
    public async Task ShouldReturnNotFoundForADraftPageAndNeverLeakItsText()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Public One", SchoolDomain);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        (await admin.PutAsync("/api/SchoolProfile", ValidProfile)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var anonymous = TestHttp.CreateDevelopmentSession(SchoolDomain);
        (await anonymous.GetAsync("/api/PublicSite")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldShowOnlyThePublishedPageOfTheHostSchool()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("Public One", SchoolDomain);
        await TestApp.AddSchoolAsync("Public Two", OtherSchoolDomain);
        using var adminOne = await SignInToSchoolAsync(one.Id, SchoolDomain, AdminEmail);
        (await adminOne.PutAsync("/api/SchoolProfile", ValidProfile)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await adminOne.PutAsync("/api/SchoolCurricula", new { kinds = new[] { "Cambridge" } })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await adminOne.PutAsync("/api/SchoolFacilities/Transport", new { description = "Buses cover 12 routes" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await adminOne.PostAsync("/api/SchoolProfile/publish")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var published = await TestHttp.CreateDevelopmentSession(SchoolDomain).GetAsync("/api/PublicSite");
        published.StatusCode.ShouldBe(HttpStatusCode.OK);
        var site = JsonDocument.Parse(await published.Content.ReadAsStringAsync()).RootElement;
        site.GetProperty("schoolName").GetString().ShouldBe("Public One");
        site.GetProperty("tagline").GetString().ShouldBe("Learning with care");
        site.GetProperty("campuses").GetArrayLength().ShouldBeGreaterThanOrEqualTo(1);
        site.GetProperty("curricula").EnumerateArray().Select(e => e.GetString()).ShouldBe(["Cambridge"]);
        site.GetProperty("facilities").EnumerateArray().Select(e => e.GetProperty("kind").GetString()).ShouldBe(["Transport"]);

        // School two has no published page, so its own domain is not found even though school one is published.
        (await TestHttp.CreateDevelopmentSession(OtherSchoolDomain).GetAsync("/api/PublicSite")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldHideFeesUnlessTheSchoolShowsThem()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Public One", SchoolDomain);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = (await ReadJsonAsync(admin, "/api/Campuses")).EnumerateArray().First().GetProperty("id").GetGuid();
        (await admin.PutAsync("/api/SchoolProfile", ValidProfile)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PostAsync("/api/ClassOfferings", OfferingBody(campus, showFee: false))).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PostAsync("/api/SchoolProfile/publish")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var site = await ReadSiteAsync(SchoolDomain);
        var offering = site.GetProperty("classOfferings").EnumerateArray().Single();
        offering.GetProperty("monthlyFee").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Test]
    public async Task ShouldShowEachCampusPhoneNumberInTheOrderTheSchoolGaveThem()
    {
        await TestApp.RunAsAdministratorAsync();
        var country = await TestApp.AddCountryAsync("PK", "Pakistan", ["en", "ur"], "en", "Asia/Karachi", "PKR");
        var school = await TestApp.AddSchoolAsync("Public One", SchoolDomain, country.Id);
        var (stateId, cityId) = await AddLocationAsync(country.Id);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        string[] phones = ["+92 21 1234567", "0300-1234567"];
        var details = new
        {
            address = "12 Main Road",
            stateId,
            cityId,
            postalCode = "75500",
            phones,
            schoolNumber = "SN-1",
            shortName = "KHI",
            latitude = 24.8607,
            longitude = 67.0011,
        };
        (await admin.PostAsync("/api/Campuses", new { name = "Karachi", details })).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PutAsync("/api/SchoolProfile", ValidProfile)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PostAsync("/api/SchoolProfile/publish")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var campus = (await ReadSiteAsync(SchoolDomain)).GetProperty("campuses").EnumerateArray()
            .Single(c => c.GetProperty("name").GetString() == "Karachi");

        campus.GetProperty("phones").EnumerateArray().Select(p => p.GetString()).ShouldBe(phones);
    }

    private static async Task<(Guid StateId, Guid CityId)> AddLocationAsync(int countryId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var state = State.CreateCustom(countryId, "Sindh", null, StateType.Province);
        context.States.Add(state);
        await context.SaveChangesAsync();
        var city = City.CreateCustom(state.Id, "Karachi", null, null, null);
        context.Cities.Add(city);
        await context.SaveChangesAsync();
        return (state.PublicId, city.PublicId);
    }

    [Test]
    public async Task ShouldHideEveryFeeWhenTheSchoolSwitchesFeesOffAndShowThemAgain()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Public One", SchoolDomain);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = (await ReadJsonAsync(admin, "/api/Campuses")).EnumerateArray().First().GetProperty("id").GetGuid();
        (await admin.PutAsync("/api/SchoolProfile", ProfileWithFees(false))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PostAsync("/api/ClassOfferings", OfferingBody(campus, showFee: true))).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PostAsync("/api/SchoolProfile/publish")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await ReadJsonAsync(admin, "/api/SchoolProfile")).GetProperty("showFeeOnPublicPage").GetBoolean().ShouldBeFalse();
        var hidden = (await ReadSiteAsync(SchoolDomain)).GetProperty("classOfferings").EnumerateArray().Single();
        hidden.GetProperty("monthlyFee").ValueKind.ShouldBe(JsonValueKind.Null);

        (await admin.PutAsync("/api/SchoolProfile", ProfileWithFees(true))).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var shown = (await ReadSiteAsync(SchoolDomain)).GetProperty("classOfferings").EnumerateArray().Single();
        shown.GetProperty("monthlyFee").GetDecimal().ShouldBe(5000m);
    }

    [Test]
    public async Task ShouldRecordAnEnquiryWithConsentOnTheHostSchoolsCampus()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Public One", SchoolDomain);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = (await ReadJsonAsync(admin, "/api/Campuses")).EnumerateArray().First().GetProperty("id").GetGuid();
        (await admin.PutAsync("/api/SchoolProfile", ValidProfile)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PostAsync("/api/SchoolProfile/publish")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var anonymous = TestHttp.CreateDevelopmentSession(SchoolDomain);

        // Without consent the form is refused and nothing is recorded.
        (await anonymous.PostAsync("/api/PublicSite/enquiries", Enquiry(campus, consent: false))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        // The Admissions module is off by default, so the form is refused until the master switches it on.
        (await anonymous.PostAsync("/api/PublicSite/enquiries", Enquiry(campus, consent: true))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        await EnableAdmissionsAsync(school.PublicId);

        using var sent = await anonymous.PostAsync("/api/PublicSite/enquiries", Enquiry(campus, consent: true));
        sent.StatusCode.ShouldBe(HttpStatusCode.OK);

        var enquiries = await ReadJsonAsync(admin, "/api/Admissions/enquiries");
        enquiries.GetArrayLength().ShouldBe(1);
        enquiries.EnumerateArray().First().GetProperty("channel").GetString().ShouldBe("Online");
    }

    [Test]
    public async Task ShouldRefuseAnEnquiryForAnotherSchoolsCampusOrAnUnpublishedPage()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("Public One", SchoolDomain);
        var two = await TestApp.AddSchoolAsync("Public Two", OtherSchoolDomain);
        using var adminOne = await SignInToSchoolAsync(one.Id, SchoolDomain, AdminEmail);
        using var adminTwo = await SignInToSchoolAsync(two.Id, OtherSchoolDomain, "admin@public-two.local");
        var campusOfOne = (await ReadJsonAsync(adminOne, "/api/Campuses")).EnumerateArray().First().GetProperty("id").GetGuid();
        (await adminOne.PutAsync("/api/SchoolProfile", ValidProfile)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await adminOne.PostAsync("/api/SchoolProfile/publish")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await EnableAdmissionsAsync(one.PublicId);

        // School two's page is a draft, so its visitors cannot apply anywhere, even to their own campus.
        var anonymousTwo = TestHttp.CreateDevelopmentSession(OtherSchoolDomain);
        (await anonymousTwo.PostAsync("/api/PublicSite/enquiries", Enquiry(campusOfOne, consent: true))).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // School one's published form refuses a campus that belongs to school two.
        var campusOfTwo = (await ReadJsonAsync(adminTwo, "/api/Campuses")).EnumerateArray().First().GetProperty("id").GetGuid();
        var anonymousOne = TestHttp.CreateDevelopmentSession(SchoolDomain);
        (await anonymousOne.PostAsync("/api/PublicSite/enquiries", Enquiry(campusOfTwo, consent: true))).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        (await ReadJsonAsync(adminOne, "/api/Admissions/enquiries")).GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task ShouldShowTheGalleryOfThePublishedPageAndServeItsImagesToAVisitor()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("Public One", SchoolDomain);
        await TestApp.AddSchoolAsync("Public Two", OtherSchoolDomain);
        using var admin = await SignInToSchoolAsync(one.Id, SchoolDomain, AdminEmail);
        (await admin.PutAsync("/api/SchoolProfile", ValidProfile)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var photo = await UploadPhotoAsync(admin, TestImages.Png, "Front gate");
        (await admin.PostAsync("/api/SchoolProfile/publish")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var site = await ReadSiteAsync(SchoolDomain);
        var listed = site.GetProperty("photos").EnumerateArray().Single();
        listed.GetProperty("id").GetGuid().ShouldBe(photo);
        listed.GetProperty("caption").GetString().ShouldBe("Front gate");
        listed.TryGetProperty("content", out _).ShouldBeFalse("the public page never carries the image bytes");

        var visitor = TestHttp.CreateDevelopmentSession(SchoolDomain);
        var image = await visitor.GetAsync($"/api/PublicSite/photos/{photo}");
        image.StatusCode.ShouldBe(HttpStatusCode.OK);
        image.Content.Headers.ContentType!.MediaType.ShouldBe("image/png");
        (await image.Content.ReadAsByteArrayAsync()).ShouldBe(TestImages.Png);

        // Another school's domain never serves this school's photo, even with the right id.
        (await TestHttp.CreateDevelopmentSession(OtherSchoolDomain).GetAsync($"/api/PublicSite/photos/{photo}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldNotServeAPhotoWhileThePageIsADraft()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Public One", SchoolDomain);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        (await admin.PutAsync("/api/SchoolProfile", ValidProfile)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var photo = await UploadPhotoAsync(admin, TestImages.Png, "Front gate");

        (await TestHttp.CreateDevelopmentSession(SchoolDomain).GetAsync($"/api/PublicSite/photos/{photo}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static async Task<Guid> UploadPhotoAsync(HttpSession admin, byte[] image, string caption)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent("Campus"), "kind" },
            { new StringContent("1"), "sortOrder" },
            { new StringContent(caption), "caption" },
        };
        var file = new ByteArrayContent(image);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "photo.png");
        using var response = await admin.PostFormAsync("/api/SchoolPhotos", form);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetGuid();
    }

    private static async Task<JsonElement> ReadSiteAsync(string domain)
    {
        using var response = await TestHttp.CreateDevelopmentSession(domain).GetAsync("/api/PublicSite");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
    }

    private static object Enquiry(Guid campusId, bool consent) => new
    {
        campusId,
        level = "Nursery",
        dateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-4),
        childName = "Ali Khan",
        parentName = "Sara Khan",
        phone = Phone,
        email = "sara@example.com",
        message = "Please call after 5 pm.",
        consentAccepted = consent,
    };

    private static object OfferingBody(Guid campusId, bool showFee) => new
    {
        campusId,
        level = "Nursery",
        academicYear = "2026-27",
        monthlyFee = 5000m,
        admissionFee = 1000m,
        currencyCode = "PKR",
        seatsTotal = 30,
        seatsAvailable = 30,
        status = "Open",
        showFee,
    };

    private static object ProfileWithFees(bool showFeeOnPublicPage) => new
    {
        tagline = "Learning with care",
        about = "A school for boys and girls in Karachi.",
        showFeeOnPublicPage,
    };

    private static readonly object ValidProfile = new
    {
        tagline = "Learning with care",
        about = "A school for boys and girls in Karachi.",
        establishedYear = 1990,
        genderPolicy = "CoEducation",
        visitingHours = "Monday to Friday, 8:00 to 14:00",
        virtualTourUrl = "https://tour.example.com/public-one",
    };

    private static async Task<JsonElement> ReadJsonAsync(HttpSession session, string path)
    {
        using var response = await session.GetAsync(path);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, path);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
    }

    /// <summary>The master tenant switches the Admissions module on for one school (paid modules come with a subscription in production).</summary>
    private static async Task EnableAdmissionsAsync(Guid schoolPublicId)
    {
        using var master = TestHttp.CreateDevelopmentSession();
        (await master.SignInAsync(TestApp.AdministratorEmail, TestApp.AdministratorPassword)).StatusCode.ShouldBe(HttpStatusCode.OK);
        using var response = await master.PutAsync($"/api/Schools/{schoolPublicId}/modules/{ModuleCode.Admissions}", new { enabled = true });
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private static async Task<HttpSession> SignInToSchoolAsync(int schoolId, string domain, string email)
    {
        await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, [Roles.Administrator]);
        var session = TestHttp.CreateDevelopmentSession(domain);
        using var response = await session.SignInAsync(email, TestApp.AdministratorPassword);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }
}
