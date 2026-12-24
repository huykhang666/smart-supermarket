using System;
using System.Windows;
using System.Windows.Media.Imaging;
using SmartSupermarket.POS.Services;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class QrPaymentWindow : FluentWindow
{
    private bool _isConfirmed = false;

    public QrPaymentWindow(decimal amount, string? orderReference = null)
    {
        InitializeComponent();
        TxtAmount.Text = $"{amount:N0} đ";

        try
        {
            var cfg = AppSettingsService.Current;
            string bankBin = cfg.VietQrBankBin.Trim();
            string accountNo = cfg.VietQrAccountNo.Trim();
            string accountName = cfg.VietQrAccountName.Trim();
            string addInfo = string.IsNullOrWhiteSpace(orderReference) ? "POS KATQ THANH TOAN" : $"POS KATQ {orderReference}";

            string qrUrl = $"https://img.vietqr.io/image/{Uri.EscapeDataString(bankBin)}-{Uri.EscapeDataString(accountNo)}-compact2.png?amount={(long)Math.Round(amount)}&addInfo={Uri.EscapeDataString(addInfo)}&accountName={Uri.EscapeDataString(accountName)}";
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(qrUrl, UriKind.Absolute);
            bitmap.DownloadCompleted += (_, _) => BtnConfirm.IsEnabled = true;
            bitmap.DownloadFailed += (_, _) => ShowQrLoadError();
            bitmap.EndInit();
            ImgQrCode.Source = bitmap;
            if (!bitmap.IsDownloading && bitmap.PixelWidth > 0)
                BtnConfirm.IsEnabled = true;
        }
        catch
        {
            ShowQrLoadError();
        }
    }

    private void ShowQrLoadError()
    {
        BtnConfirm.IsEnabled = false;
        TxtAmount.Text = "Không tải được mã VietQR";
    }

    private void TitleBar_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            DragMove();
        }
    }

    private void BtnConfirm_Click(object sender, RoutedEventArgs e)
    {
        if (_isConfirmed) return;
        _isConfirmed = true;
        if (sender is System.Windows.Controls.Button btn) btn.IsEnabled = false;
        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
