using System;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Nodaly.AutomatedTests.Core;
using Nodaly.AutomatedTests.Models;
using Nodaly.AutomatedTests.Pages;

namespace Nodaly.AutomatedTests.Interactions;

/// <summary>
/// Workflow on the shared booking picker (_BookingPicker.cshtml). Both the patient request page and the
/// clinic walk-in page render this same partial, so the behaviour lives here once.
/// </summary>
public abstract class BookingPickerInteractions : InteractionBase
{
    protected BookingPickerPage Picker { get; }

    protected BookingPickerInteractions(IPage page) : base(page) => Picker = new BookingPickerPage(page);

    /// <summary>Step 1 of the picker: select the doctor, enter the date and click "Show available times".</summary>
    public async Task ChooseDoctorAndDateAsync(string doctorName, DateOnly date)
    {
        var doctorValue = await GetOptionValueAsync(Picker.DoctorOption(doctorName), $"doctor '{doctorName}'");
        if (await Picker.DoctorSelect.InputValueAsync() != doctorValue)
        {
            await Picker.DoctorSelect.SelectOptionAsync(doctorValue);
            await Page.WaitForURLAsync(new System.Text.RegularExpressions.Regex($@"[?&]doctorId={System.Text.RegularExpressions.Regex.Escape(doctorValue)}(?:&|$)"));
        }
        if (!await Picker.DateInput.IsVisibleAsync())
            await Picker.ShowScheduleButton.ClickAsync();
        await Picker.DateInput.WaitForAsync();
        await Picker.DateInput.FillAsync(UiFormat.IsoDate(date));
        await Page.RunAndWaitForNavigationAsync(() => Picker.ShowTimesButton.ClickAsync());
        await Picker.TimesHeading.WaitForAsync();   // "2. Pick a time on <date>"
    }

    /// <summary>True when the time is currently offered as a free slot.</summary>
    public async Task<bool> IsTimeOfferedAsync(TimeOnly time) =>
        await Picker.TimeRadio(UiFormat.SlotValue(time)).CountAsync() > 0;

    public async Task SelectTimeAsync(TimeOnly time)
    {
        var value = UiFormat.SlotValue(time);
        await Picker.TimeOption(value).ClickAsync();
        if (!await Picker.TimeRadio(value).IsCheckedAsync())
            throw new InvalidOperationException($"The {value} slot could not be selected.");
    }

    public Task EnterReasonAsync(string reason) => Picker.ReasonInput.FillAsync(reason);

    /// <summary>Number of characters currently in the reason box (shows whether maxlength truncated the input).</summary>
    public async Task<int> GetEnteredReasonLengthAsync() => (await Picker.ReasonInput.InputValueAsync()).Length;

    protected static async Task<string> GetOptionValueAsync(ILocator option, string description)
    {
        if (await option.CountAsync() == 0)
            throw new InvalidOperationException($"The {description} is not listed in the selection box.");

        return await option.First.GetAttributeAsync("value")
               ?? throw new InvalidOperationException($"The {description} option has no value.");
    }
}
