using System;

namespace Nodaly.AutomatedTests.Models;

public sealed record Account(string Email, string Password);

public sealed record PatientAccount(
    string FullName,
    string Email,
    string Password,
    string ContactNumber,
    DateOnly Birthdate,
    string Sex,
    string Address);
