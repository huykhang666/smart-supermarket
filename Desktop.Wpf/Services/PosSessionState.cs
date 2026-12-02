using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using SmartSupermarket.POS.Models;

namespace SmartSupermarket.POS.Services;

/// <summary>
/// Giữ trạng thái phiên làm việc POS của nhân viên khi chuyển đổi qua lại giữa các trang.
/// </summary>
public static class PosSessionState
{
    public static ObservableCollection<CartItem> CartItems { get; } = new();
    public static List<ParkedOrder> ParkedOrders { get; } = new();

    public static int? CurrentCustomerId { get; set; }
    public static string CustomerName { get; set; } = "Khách Lẻ";
    public static string CustomerPhone { get; set; } = string.Empty;
    public static string CustomerTier { get; set; } = string.Empty;
    public static int CustomerLoyaltyPoints { get; set; }

    public static string AppliedPromoCode { get; set; } = string.Empty;
    public static string AppliedPromoName { get; set; } = string.Empty;
    public static decimal DiscountAmount { get; set; }
    public static int SelectedPaymentMethod { get; set; } = 1; // 1: Tiền mặt, 2: VietQR, 3: Thẻ POS

    public static ShiftSessionInfo? CurrentShift { get; set; }
    public static List<StaffNotificationItem> Notifications { get; } = new();
    public static Dictionary<string, bool> StaffChecklist { get; } = new();

    public static event Action? StateChanged;

    public static void NotifyStateChanged() => StateChanged?.Invoke();

    public static void ResetCartAndCustomer()
    {
        CartItems.Clear();
        CurrentCustomerId = null;
        CustomerName = "Khách Lẻ";
        CustomerPhone = string.Empty;
        CustomerTier = string.Empty;
        CustomerLoyaltyPoints = 0;
        AppliedPromoCode = string.Empty;
        AppliedPromoName = string.Empty;
        DiscountAmount = 0;
        SelectedPaymentMethod = 1;
        NotifyStateChanged();
    }

    public static void ResetAllOnLogout()
    {
        ResetCartAndCustomer();
        ParkedOrders.Clear();
        CurrentShift = null;
        Notifications.Clear();
        StaffChecklist.Clear();
    }
}
