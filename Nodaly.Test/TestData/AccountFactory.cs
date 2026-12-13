using System;
using Nodaly.AutomatedTests.Config;
using Nodaly.AutomatedTests.Models;

namespace Nodaly.AutomatedTests.TestData;

/// <summary>Creates unique, fictional patient identities so every test starts with an empty "My Appointments".</summary>
public static class AccountFactory
{
    public static PatientAccount CreatePatient(string label)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        return new PatientAccount(
            FullName: $"QA Patient {label.ToUpperInvariant()} {suffix}",
            Email: $"qa.patient.{label.ToLowerInvariant()}.{suffix}@test.com",
            Password: TestSettings.TestPassword,
            ContactNumber: "09171234567",
            Birthdate: new DateOnly(1990, 1, 15),
            Sex: "Female",
            Address: "1 Fictional Street, Lapu-Lapu City");
    }
}
