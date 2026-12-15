using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Nodaly.AutomatedTests.Core;
using Nodaly.AutomatedTests.Models;
using Nodaly.AutomatedTests.Pages;

namespace Nodaly.AutomatedTests.Interactions;

/// <summary>Sign-in and patient self-registration. Authentication is test SETUP only (Test Plan, section 8).</summary>
public sealed class AuthInteractions : InteractionBase
{
    private readonly SignInPage _signIn;
    private readonly PatientSignUpPage _signUp;

    public AuthInteractions(IPage page) : base(page)
    {
        _signIn = new SignInPage(page);
        _signUp = new PatientSignUpPage(page);
    }

    public Task SignInAsync(Account account) => SignInAsync(account.Email, account.Password);

    public async Task SignInAsync(string email, string password)
    {
        await GotoAsync(SignInPage.Path);
        await _signIn.EmailInput.FillAsync(email);
        await _signIn.PasswordInput.FillAsync(password);
        await Page.RunAndWaitForNavigationAsync(() => _signIn.SubmitButton.ClickAsync());

        // Success lands on a dashboard (user panel in the sidebar); failure re-renders the form with an alert.
        await Shell.UserPanel.Or(_signIn.ErrorAlert).First.WaitForAsync();
        if (await _signIn.ErrorAlert.CountAsync() > 0)
        {
            var reason = (await _signIn.ErrorAlert.First.TextContentAsync())?.Trim();
            throw new InvalidOperationException($"Sign-in failed for '{email}': {reason}");
        }
    }

    public async Task RegisterPatientAsync(PatientAccount patient)
    {
        await GotoAsync(PatientSignUpPage.Path);
        await _signUp.FullNameInput.FillAsync(patient.FullName);
        await _signUp.EmailInput.FillAsync(patient.Email);
        await _signUp.ContactNumberInput.FillAsync(patient.ContactNumber);
        await _signUp.PasswordInput.FillAsync(patient.Password);
        await _signUp.ConfirmPasswordInput.FillAsync(patient.Password);
        await _signUp.BirthdateInput.FillAsync(patient.Birthdate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        await _signUp.SexSelect.SelectOptionAsync(patient.Sex);
        await _signUp.AddressInput.FillAsync(patient.Address);
        await Page.RunAndWaitForNavigationAsync(() => _signUp.SubmitButton.ClickAsync());

        // Success redirects to the sign-in page with a success notice; failure re-renders the form with an alert.
        await _signIn.SuccessAlert.Or(_signUp.ErrorAlert).First.WaitForAsync();
        if (await _signUp.ErrorAlert.CountAsync() > 0)
        {
            var reason = (await _signUp.ErrorAlert.First.TextContentAsync())?.Trim();
            throw new InvalidOperationException($"Patient registration failed for '{patient.Email}': {reason}");
        }
    }
}
