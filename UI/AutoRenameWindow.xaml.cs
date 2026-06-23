using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace RevitViewRenamer_R24.UI
{
    public class RuleItem : INotifyPropertyChanged
    {
        public bool IsParameter { get; set; }
        public bool IsSeparator => !IsParameter;

        private string? _selectedParameter;
        public string? SelectedParameter
        {
            get { return _selectedParameter; }
            set { _selectedParameter = value; OnPropertyChanged(nameof(SelectedParameter)); }
        }

        private string? _separatorText;
        public string? SeparatorText
        {
            get { return _separatorText; }
            set { _separatorText = value; OnPropertyChanged(nameof(SeparatorText)); }
        }

        public Dictionary<string, string> ParameterOptions { get; } = new Dictionary<string, string>
        {
            { "SheetNumber", "Sheet Number" },
            { "SheetName", "Sheet Name" },
            { "ViewCategory", "View Category" },
            { "TitleOnSheet", "Title on Sheet" },
            { "ViewScale", "View Scale" },
            { "AssociatedLevel", "Associated Level" },
            { "Counter", "Counter (01, 02...)" }
        };

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    public class CategoryTab
    {
        public string Header { get; set; }
        public ObservableCollection<ViewItemModel> Views { get; set; }
        public ICollectionView ViewSource { get; set; }
        public ObservableCollection<RuleItem> Rules { get; set; } = new ObservableCollection<RuleItem>();

        public CategoryTab(string header, IEnumerable<ViewItemModel> views)
        {
            Header = header;
            Views = new ObservableCollection<ViewItemModel>(views);
            ViewSource = CollectionViewSource.GetDefaultView(Views);

            // Add default rules per tab
            Rules.Add(new RuleItem { IsParameter = true, SelectedParameter = "SheetNumber" });
            Rules.Add(new RuleItem { IsParameter = false, SeparatorText = "-" });
            Rules.Add(new RuleItem { IsParameter = true, SelectedParameter = "ViewCategory" });
            Rules.Add(new RuleItem { IsParameter = false, SeparatorText = "_" });
            Rules.Add(new RuleItem { IsParameter = true, SelectedParameter = "Counter" });
        }
    }

    public partial class AutoRenameWindow : Window
    {
        public ObservableCollection<CategoryTab> Tabs { get; set; } = new ObservableCollection<CategoryTab>();
        private List<ViewItemModel> _allViews;

        public AutoRenameWindow(List<ViewItemModel> viewsOnSheet)
        {
            InitializeComponent();
            _allViews = viewsOnSheet;
            
            tabControlCategories.ItemsSource = Tabs;

            // Generate Tabs by Category
            var categories = _allViews.Select(v => v.ViewCategory).Distinct().OrderBy(c => c).ToList();
            foreach (var cat in categories)
            {
                var viewsInCat = _allViews.Where(v => v.ViewCategory == cat).ToList();
                Tabs.Add(new CategoryTab(cat ?? "Other", viewsInCat));
            }
            if (Tabs.Count > 0) tabControlCategories.SelectedIndex = 0;

            // Setup Sheet Filter
            var sheetNumbers = _allViews.Where(v => !string.IsNullOrEmpty(v.SheetNumber)).Select(v => v.SheetNumber).Distinct().OrderBy(s => s).ToList();
            cmbSheetFilter.Items.Add("All Sheets");
            foreach(var s in sheetNumbers)
            {
                var sheetName = _allViews.FirstOrDefault(v => v.SheetNumber == s)?.SheetName ?? "";
                cmbSheetFilter.Items.Add($"{s} - {sheetName}");
            }
            cmbSheetFilter.SelectedIndex = 0;
        }

        private void BtnAddParameter_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement el && el.DataContext is CategoryTab tab)
            {
                tab.Rules.Add(new RuleItem { IsParameter = true, SelectedParameter = "ViewCategory" });
            }
        }

        private void BtnAddSeparator_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement el && el.DataContext is CategoryTab tab)
            {
                tab.Rules.Add(new RuleItem { IsParameter = false, SeparatorText = "-" });
            }
        }

        private void BtnRemoveRule_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is RuleItem rule)
            {
                // To find which tab this rule belongs to, we can look up the DataContext of the visual parent
                // But simpler: just find it in Tabs
                foreach(var tab in Tabs)
                {
                    if (tab.Rules.Contains(rule))
                    {
                        tab.Rules.Remove(rule);
                        break;
                    }
                }
            }
        }

        private void BtnMoveLeft_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is RuleItem rule)
            {
                foreach(var tab in Tabs)
                {
                    if (tab.Rules.Contains(rule))
                    {
                        int idx = tab.Rules.IndexOf(rule);
                        if (idx > 0)
                        {
                            tab.Rules.Move(idx, idx - 1);
                        }
                        break;
                    }
                }
            }
        }

        private void BtnMoveRight_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is RuleItem rule)
            {
                foreach (var tab in Tabs)
                {
                    if (tab.Rules.Contains(rule))
                    {
                        int idx = tab.Rules.IndexOf(rule);
                        if (idx >= 0 && idx < tab.Rules.Count - 1)
                        {
                            tab.Rules.Move(idx, idx + 1);
                        }
                        break;
                    }
                }
            }
        }

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (Tabs == null) return;

            int sheetIndex = cmbSheetFilter?.SelectedIndex ?? 0;
            string selectedSheet = sheetIndex > 0 ? (cmbSheetFilter?.SelectedItem?.ToString()?.Split(' ')[0] ?? "") : "";
            int depIndex = cmbDependencyFilter?.SelectedIndex ?? 0;
            int textFilterType = cmbTextFilterType?.SelectedIndex ?? 2;
            string searchText = txtLiveFilter?.Text?.Trim() ?? "";
            bool showSelectedOnly = chkShowSelectedOnly?.IsChecked == true;

            foreach(var tab in Tabs)
            {
                tab.ViewSource.Filter = item =>
                {
                    if (!(item is ViewItemModel v)) return false;

                    if (sheetIndex > 0 && v.SheetNumber != selectedSheet) return false;
                    if (depIndex == 1 && v.DependencyStatus != "Host") return false;
                    if (depIndex == 2 && v.DependencyStatus != "Dependent") return false;
                    if (depIndex == 3 && v.DependencyStatus != "None") return false;
                    
                    if (showSelectedOnly && !v.IsSelected) return false;

                    if (!string.IsNullOrEmpty(searchText))
                    {
                        string orig = v.OriginalName ?? "";
                        if (textFilterType == 0 && !orig.StartsWith(searchText, StringComparison.OrdinalIgnoreCase)) return false;
                        if (textFilterType == 1 && !orig.EndsWith(searchText, StringComparison.OrdinalIgnoreCase)) return false;
                        if (textFilterType == 2 && orig.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) < 0) return false;
                        if (textFilterType == 3 && orig.StartsWith(searchText, StringComparison.OrdinalIgnoreCase)) return false;
                        if (textFilterType == 4 && orig.EndsWith(searchText, StringComparison.OrdinalIgnoreCase)) return false;
                        if (textFilterType == 5 && orig.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0) return false;
                    }

                    return true;
                };
            }
        }

        private void BtnSelectAll_Click(object sender, RoutedEventArgs e)
        {
            if (tabControlCategories.SelectedItem is CategoryTab activeTab)
            {
                foreach (var v in activeTab.ViewSource.Cast<ViewItemModel>())
                {
                    v.IsSelected = true;
                }
            }
        }

        private void BtnSelectNone_Click(object sender, RoutedEventArgs e)
        {
            if (tabControlCategories.SelectedItem is CategoryTab activeTab)
            {
                foreach (var v in activeTab.ViewSource.Cast<ViewItemModel>())
                {
                    v.IsSelected = false;
                }
            }
        }

        private void BtnGeneratePreview_Click(object sender, RoutedEventArgs e)
        {
            // Reset NewName for unselected views
            foreach (var v in _allViews.Where(v => !v.IsSelected))
            {
                v.NewName = v.OriginalName;
                v.Status = "None";
            }

            var counters = new Dictionary<string, int>();

            foreach(var tab in Tabs)
            {
                var sortedViews = tab.Views.Where(v => v.IsSelected).OrderBy(v => 
                {
                    if (int.TryParse(v.DetailNumber, out int dn)) return dn;
                    return 9999;
                }).ThenBy(v => v.DetailNumber).ToList();

                foreach(var v in sortedViews)
                {
                    string groupKey = $"{v.SheetNumber}_{v.ViewCategory}_{v.ViewType}";
                    if (!counters.ContainsKey(groupKey)) counters[groupKey] = 1;
                    else counters[groupKey]++;

                    string currentCount = counters[groupKey].ToString("D2");

                    string newName = "";
                    foreach(var r in tab.Rules)
                    {
                        if (r.IsParameter)
                        {
                            if (r.SelectedParameter == "SheetNumber") newName += v.SheetNumber;
                            else if (r.SelectedParameter == "SheetName") newName += v.SheetName;
                            else if (r.SelectedParameter == "ViewCategory") newName += v.ViewCategory;
                            else if (r.SelectedParameter == "TitleOnSheet") newName += v.TitleOnSheet;
                            else if (r.SelectedParameter == "ViewScale") newName += v.ViewScale;
                            else if (r.SelectedParameter == "AssociatedLevel") newName += v.AssociatedLevel;
                            else if (r.SelectedParameter == "Counter") newName += currentCount;
                        }
                        else
                        {
                            newName += r.SeparatorText;
                        }
                    }

                    v.NewName = newName;
                    v.Status = "Pending";
                }
            }
            
            // Trigger refresh
            foreach(var tab in Tabs)
            {
                tab.ViewSource.Refresh();
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        private void BtnApply_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = true;
            this.Close();
        }
    }
}
