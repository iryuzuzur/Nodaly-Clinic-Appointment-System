using System.Collections.Generic;
using Nodaly.AutomatedTests.Config;
using Nodaly.AutomatedTests.Models;

namespace Nodaly.AutomatedTests.TestData;

/// <summary>Fixture identities of F-06 (TC-26 to TC-30). They are created by the F-06 SQL seed script, never by the tests.</summary>
public static class F06TestData
{
    public sealed record ExpectedAppointment(string Reason, string Patient, string Doctor, string Clinic, string Status);

    public const string ClinicBName = "QA F06 Clinic B";

    // One doctor account per case: the plan requires "no other appointments" for Doctor A in TC-28, TC-29 and TC-30.
    public static Account Doctor28A => new("f06.doc28a@qa-f06.test", TestSettings.TestPassword);
    public static Account Doctor29A => new("f06.doc29a@qa-f06.test", TestSettings.TestPassword);
    public static Account Doctor30A => new("f06.doc30a@qa-f06.test", TestSettings.TestPassword);

    public const string Tc26Prefix = "TC26-";
    public const string Tc27Prefix = "TC27-";

    public static IReadOnlyList<ExpectedAppointment> Tc26 => new[]
    {
        new ExpectedAppointment("TC26-A-PENDING",   "QA F06 Patient 26A", "QA F06 Doctor 26A", TestSettings.ClinicAName, "Pending"),
        new ExpectedAppointment("TC26-A-APPROVED",  "QA F06 Patient 26A", "QA F06 Doctor 26A", TestSettings.ClinicAName, "Approved"),
        new ExpectedAppointment("TC26-A-COMPLETED", "QA F06 Patient 26A", "QA F06 Doctor 26A", TestSettings.ClinicAName, "Completed"),
        new ExpectedAppointment("TC26-A-CANCELLED", "QA F06 Patient 26A", "QA F06 Doctor 26A", TestSettings.ClinicAName, "Cancelled"),
        new ExpectedAppointment("TC26-B-PENDING",   "QA F06 Patient 26B", "QA F06 Doctor 26C", ClinicBName, "Pending"),
        new ExpectedAppointment("TC26-B-APPROVED",  "QA F06 Patient 26B", "QA F06 Doctor 26C", ClinicBName, "Approved"),
        new ExpectedAppointment("TC26-B-COMPLETED", "QA F06 Patient 26B", "QA F06 Doctor 26C", ClinicBName, "Completed"),
        new ExpectedAppointment("TC26-B-CANCELLED", "QA F06 Patient 26B", "QA F06 Doctor 26C", ClinicBName, "Cancelled"),
    };
}