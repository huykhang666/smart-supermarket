using System.Linq;
using System.Windows;
using System.Windows.Input;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class NotificationsPopupWindow : FluentWindow
{
    public NotificationsPopupWindow()
    {
        InitializeComponent();
        RefreshList();
    }

    private void RefreshList()
    {
        var items = PosSessionState.Notifications.ToList();
        IcNotifications.ItemsSource = items;
        PnlEmpty.Visibility = items.Any() ? Visibility.Collapsed : Visibility.Visible;
    }

    private void NotificationItem_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement el && el.Tag is StaffNotificationItem item)
        {
            item.IsRead = true;
            RefreshList();
            PosSessionState.NotifyStateChanged();
        }
    }

    private void BtnMarkAllRead_Click(object sender, RoutedEventArgs e)
    {
        foreach (var n in PosSessionState.Notifications)
            n.IsRead = true;
        RefreshList();
        PosSessionState.NotifyStateChanged();
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Left) DragMove(); }
}
