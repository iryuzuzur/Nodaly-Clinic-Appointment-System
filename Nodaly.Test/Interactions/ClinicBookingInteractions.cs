using Microsoft.Playwright;
using Nodaly.AutomatedTests.Models;
using Nodaly.AutomatedTests.Pages;
using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Nodaly.AutomatedTests.Interactions;

/// <summary>Clinic ▸ Book Walk-in workflow.</summary>
public sealed class ClinicBookingInteractions : BookingPickerInteractions
{
    private readonly ClinicBookWalkInPage _view;

    public ClinicBookingInteractions(IPage page) : base(page) => _view = new ClinicBookWalkInPage(page);

    public async Task OpenAsync()
    {
        await GotoAsync(ClinicBookWalkInPage.Path);
        await _view.Heading.WaitForAsync();
    }

    /// <summary>
    /// Uses "Other patient: ID or email". A patient only appears in the patient list once they have an
    /// appointment at the clinic (or are looked up this way), so a brand-new Patient A must be found first.
    /// </summary>
    public async Task FindPatientByEmailAsync(string email)
    {
        await _view.FindPatientInput.FillAsync(email);
        await _view.FindPatientButton.ClickAsync();
        await Page.WaitForURLAsync(new Regex("[?&]find="));
        await _view.Heading.WaitForAsync();

        if (await Shell.ErrorFlash.CountAsync() > 0)
        {
            var text = (await Shell.ErrorFlash.First.TextContentAsync())?.Trim();
            throw new InvalidOperationException($"Patient '{email}' could not be found: {text}");
        }
    }

    public async Task SelectPatientAsync(string patientFullName)
    {
        var value = await GetOptionValueAsync(Picker.PatientOption(patientFullName), $"patient '{patientFullName}'");
        if (await Picker.PatientSelect.InputValueAsync() != value || !await Picker.DoctorSelect.IsVisibleAsync())
        {
            await Picker.PatientSelect.SelectOptionAsync(value);
            await Page.WaitForURLAsync(new Regex($@"[?&]patientId={Regex.Escape(value)}(?:&|$)"));
        }
        await Picker.DoctorSelect.WaitForAsync();
    }

    /// <summary>Select Patient + Doctor + Date and click "Show available times".</summary>
    public async Task OpenPickerAsync(string patientFullName, string doctorName, DateOnly date)
    {
        await SelectPatientAsync(patientFullName);
        await ChooseDoctorAndDateAsync(doctorName, date);
    }

    public Task<bool> IsApproveNowCheckedAsync() => Picker.ApproveNowCheckbox.IsCheckedAsync();

    public async Task SetApproveNowAsync(bool approve) => await Picker.ApproveNowCheckbox.SetCheckedAsync(approve);

    /// <summary>Clicks "Book appointment" and returns the resulting banner.</summary>
    public async Task<FlashMessage> SubmitBookingAsync()
    {
        await Page.RunAndWaitForNavigationAsync(() => Picker.BookAppointmentButton.ClickAsync());
        return await WaitForFlashAsync();
    }

    // ClinicBookingInteractions
    public async Task<bool> IsPatientListedAsync(string fullName) =>
        await Picker.PatientOption(fullName).CountAsync() > 0;

    /// <returns>null when found, otherwise the error text ("No active patient has that ID or email.").</returns>
    public async Task<string?> TryFindPatientByEmailAsync(string email)
    {
        await _view.FindPatientInput.FillAsync(email);
        await _view.FindPatientButton.ClickAsync();
        await Page.WaitForURLAsync(new Regex("find="));   // avoids the heading race in FindPatientByEmailAsync
        return await Shell.ErrorFlash.CountAsync() > 0
            ? (await Shell.ErrorFlash.First.TextContentAsync())?.Trim()
            : null;
    }
}
