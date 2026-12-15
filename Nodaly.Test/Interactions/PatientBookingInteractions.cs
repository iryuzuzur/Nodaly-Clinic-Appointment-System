using System;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Nodaly.AutomatedTests.Models;
using Nodaly.AutomatedTests.Pages;

namespace Nodaly.AutomatedTests.Interactions;

/// <summary>Patient ▸ Request Appointment workflow.</summary>
public sealed class PatientBookingInteractions : BookingPickerInteractions
{
    public PatientBookingInteractions(IPage page) : base(page) { }

    public Task OpenAsync() => GotoAsync(PatientRequestAppointmentPage.Path);

    /// <summary>"Open Request appointment; select Doctor and Date; click Show available times."</summary>
    public async Task OpenPickerAsync(string doctorName, DateOnly date)
    {
        await OpenAsync();
        await ChooseDoctorAndDateAsync(doctorName, date);
    }

    /// <summary>Clicks "Submit request" and returns the resulting banner.</summary>
    public async Task<FlashMessage> SubmitRequestAsync()
    {
        await Page.RunAndWaitForNavigationAsync(() => Picker.SubmitRequestButton.ClickAsync());
        return await WaitForFlashAsync();
    }

    /// <summary>Selects the time, fills the reason and submits.</summary>
    public async Task<FlashMessage> RequestAppointmentAsync(TimeOnly time, string reason)
    {
        await SelectTimeAsync(time);
        await EnterReasonAsync(reason);
        return await SubmitRequestAsync();
    }
}
