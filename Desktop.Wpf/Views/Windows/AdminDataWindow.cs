using System;
using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace SmartSupermarket.POS.Views.Windows;

internal sealed class AdminDataWindow : Window
{
    internal DataGrid Table { get; }
    internal StackPanel Actions { get; }

    internal AdminDataWindow(DependencyObject owner, string title, IEnumerable items,
        params (string Header, string Path, bool Center, string? Format)[] columns)
    {
        Owner = GetWindow(owner);
        Title = title;
        Width = 850;
        Height = 500;
        MinWidth = 500;
        MinHeight = 320;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "AppBackgroundBrush");

        var panel = new DockPanel { Margin = new Thickness(20) };
        var heading = new TextBlock { Text = title, FontSize = 19, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12) };
        DockPanel.SetDock(heading, Dock.Top);
        panel.Children.Add(heading);

        Actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        DockPanel.SetDock(Actions, Dock.Bottom);
        panel.Children.Add(Actions);
        AddAction("Đóng", (_, _) => Close()).IsCancel = true;

        Table = new DataGrid
        {
            ItemsSource = items,
            AutoGenerateColumns = false,
            CanUserAddRows = false,
            IsReadOnly = true,
            RowHeight = 40,
            SelectionMode = DataGridSelectionMode.Single,
            HeadersVisibility = DataGridHeadersVisibility.Column,
            GridLinesVisibility = DataGridGridLinesVisibility.None,
            RowStyle = (Style)FindResource("TechDataGridRow")
        };
        foreach (var column in columns)
        {
            Table.Columns.Add(new DataGridTextColumn
            {
                Header = column.Header,
                Binding = new Binding(column.Path) { StringFormat = column.Format, TargetNullValue = "—" },
                Width = new DataGridLength(column.Center ? 1 : 2, DataGridLengthUnitType.Star),
                MinWidth = column.Center ? 100 : 155,
                ElementStyle = (Style)FindResource(column.Center ? "TechTableCenteredText" : "TechTableText"),
                HeaderStyle = (Style)FindResource(column.Center ? "TechCenterDataGridHeader" : "TechDataGridHeader")
            });
        }
        var tableHost = new Grid();
        tableHost.Children.Add(Table);
        var empty = new TextBlock
        {
            Text = "Chưa có dữ liệu.",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
        var emptyStyle = new Style(typeof(TextBlock));
        emptyStyle.Setters.Add(new Setter(VisibilityProperty, Visibility.Collapsed));
        var trigger = new DataTrigger { Binding = new Binding(nameof(DataGrid.HasItems)) { Source = Table }, Value = false };
        trigger.Setters.Add(new Setter(VisibilityProperty, Visibility.Visible));
        emptyStyle.Triggers.Add(trigger);
        empty.Style = emptyStyle;
        tableHost.Children.Add(empty);
        panel.Children.Add(tableHost);
        Content = panel;
    }

    internal Button AddAction(string label, RoutedEventHandler click)
    {
        var button = new Button { Content = label, Style = (Style)FindResource("TechSecondaryBtn"), Margin = new Thickness(8, 0, 0, 0) };
        button.Click += click;
        Actions.Children.Add(button);
        return button;
    }
}
