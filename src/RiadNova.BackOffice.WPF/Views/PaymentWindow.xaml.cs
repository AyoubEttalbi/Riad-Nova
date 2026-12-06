using System.Windows;
using RiadNova.Application.DTOs;
using RiadNova.BackOffice.WPF.Services;
using RiadNova.Domain.Enums;

namespace RiadNova.BackOffice.WPF.Views;

public partial class PaymentWindow : Window
{
    private readonly ApiClient _api;

    public bool PaymentRegistered { get; private set; }

    public PaymentWindow(ApiClient api, IReadOnlyList<ReservationDto> reservations, ReservationDto? selected)
    {
        InitializeComponent();
        _api = api;
        ReservationCombo.ItemsSource = reservations;
        MethodCombo.ItemsSource = Enum.GetValues<PaymentMethod>();
        MethodCombo.SelectedIndex = 0;

        if (selected is not null)
            ReservationCombo.SelectedItem = selected;
        else if (reservations.Count > 0)
            ReservationCombo.SelectedIndex = 0;
    }

    private void ReservationCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (ReservationCombo.SelectedItem is ReservationDto selected)
            AmountBox.Text = selected.TotalPrice.ToString("0.00");
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    private async void Pay_Click(object sender, RoutedEventArgs e)
    {
        if (ReservationCombo.SelectedItem is not ReservationDto reservation)
        {
            ResultText.Text = "Select a reservation.";
            return;
        }

        if (!decimal.TryParse(AmountBox.Text, out var amount))
        {
            ResultText.Text = "Enter a valid amount.";
            return;
        }

        ResultText.Text = "Saving...";
        try
        {
            await _api.PostAsync<PaymentDto>("api/payments", new
            {
                ReservationId = reservation.Id,
                Amount = amount,
                Method = MethodCombo.SelectedItem is PaymentMethod method ? method : PaymentMethod.Cash,
                TransactionReference = $"RN-{DateTime.UtcNow:yyyyMMddHHmmss}"
            });

            ResultText.Text = $"Payment registered for {reservation.Reference}.";
            PaymentRegistered = true;
            Close();
        }
        catch (Exception ex)
        {
            ResultText.Text = ex.Message;
        }
    }
}
