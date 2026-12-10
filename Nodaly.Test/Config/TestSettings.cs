using System;
using System.Globalization;
using Nodaly.AutomatedTests.Models;
using NUnit.Framework;

namespace Nodaly.AutomatedTests.Config;

/// <summary>
/// Single place for every configurable value.
/// Resolution order for each value:
///   1. NUnit run parameter (a .runsettings file, key shown in the first argument)
///   2. Environment variable (second argument)
///   3. Default (third argument) – each default was verified against the project files, see comments.
/// </summary>
public static class TestSettings
{
    // Application URL. Default = the "http" profile in Properties/launchSettings.json.
    // If you run the "https" profile use https://localhost:7090 instead.
    public static string BaseUrl => Get("BaseUrl", "NODALY_BASE_URL", "https://localhost:7090").TrimEnd('/');

    // All seeded accounts share one password – SQL/dbsetup.md, section 4.2 ("Pass1234").
    // Local/test databases only. Override it for any other environment.
    public static string TestPassword => Get("TestPassword", "NODALY_TEST_PASSWORD", "Pass1234");

    // "Clinic A" – approved clinic account from SQL/dbsetup.md, section 4.2.
    public static Account ClinicA => new(Get("ClinicAEmail", "NODALY_CLINIC_A_EMAIL", "clinic1@test.com"), TestPassword);

    // Seeded accounts from SQL/dbsetup.md section 4.2.
    public static Account DoctorAAccount => new(Get("DoctorAEmail", "NODALY_DOCTOR_A_EMAIL", "doctor1@test.com"), TestPassword);
    public static Account AdminAccount => new(Get("AdminEmail", "NODALY_ADMIN_EMAIL", "admin1@test.com"), TestPassword);

    // Clinic name as displayed by the app (dbsetup.md, 12.2).
    public static string ClinicAName => Get("ClinicAName", "NODALY_CLINIC_A_NAME", "Nodaly Approved Clinic");

    // "Doctor A" – approved doctor under Clinic A (dbsetup.md, 12.3).
    public static string DoctorAName => Get("DoctorAName", "NODALY_DOCTOR_A_NAME", "Dr. Test Account");

    // Scheduling:SlotMinutes in the application's appsettings.json (test plan: "30 minutes as configured").
    public static int SlotMinutes =>
        int.Parse(Get("SlotMinutes", "NODALY_SLOT_MINUTES", "30"), CultureInfo.InvariantCulture);

    // Cancels leftover Pending/Approved bookings of Doctor A on Date A before the run, so a crashed
    // earlier run cannot block the 09:00 / 10:00 slots. Test databases only.
    public static bool ClearStaleBookings =>
        bool.Parse(Get("ClearStaleBookings", "NODALY_CLEAR_STALE_BOOKINGS", "true"));

    // The app formats dates/times (UiHelper: "MMM d, yyyy" / "h:mm tt") with the server's culture.
    // Leave empty when tests and app run on the same machine; otherwise set e.g. "en-US".
    public static CultureInfo UiCulture
    {
        get
        {
            var name = Get("UiCulture", "NODALY_UI_CULTURE", "");
            return string.IsNullOrWhiteSpace(name) ? CultureInfo.CurrentCulture : CultureInfo.GetCultureInfo(name);
        }
    }

    private static string Get(string parameterName, string environmentVariable, string fallback)
    {
        var parameter = TestContext.Parameters.Get(parameterName);
        if (!string.IsNullOrWhiteSpace(parameter)) return parameter;

        var env = Environment.GetEnvironmentVariable(environmentVariable);
        return string.IsNullOrWhiteSpace(env) ? fallback : env;
    }
}
