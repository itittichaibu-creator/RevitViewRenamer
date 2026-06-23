using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace RevitViewRenamer_R24.UI
{
    public partial class RenamerWindow : Window
    {
        private Document _doc;
        public ObservableCollection<ViewItemModel> Views { get; set; } = new ObservableCollection<ViewItemModel>();

        public int UpdateTrigger
        {
            get { return (int)GetValue(UpdateTriggerProperty); }
            set { SetValue(UpdateTriggerProperty, value); }
        }

        public static readonly DependencyProperty UpdateTriggerProperty =
            DependencyProperty.Register("UpdateTrigger", typeof(int), typeof(RenamerWindow), new PropertyMetadata(0));

        public RenamerWindow(Document doc)
        {
            InitializeComponent();
            _doc = doc;
            dataGridViews.ItemsSource = Views;

            // Setup Collection View Source
            var cvs = System.Windows.Data.CollectionViewSource.GetDefaultView(Views);

            // Subscribe to selection change to trigger UI update
            ViewItemModel.SelectionChanged += (s, e) => { UpdateTrigger++; };

            LoadViews();
        }

        private void LoadViews()
        {
            Views.Clear();
            
            // Pre-load Sheet Names
            var sheetDict = new FilteredElementCollector(_doc)
                .OfClass(typeof(ViewSheet))
                .Cast<ViewSheet>()
                .ToDictionary(s => s.SheetNumber, s => s.Name);

            // Get all views loaded in the document that are not templates
            FilteredElementCollector collector = new FilteredElementCollector(_doc);
            collector.OfClass(typeof(View));

            var viewList = collector.Cast<View>().Where(v => !v.IsTemplate).OrderBy(v => v.Name).ToList();

            foreach (var v in viewList)
            {
                string viewTypeName = v.ViewType.ToString();
                if (v.GetTypeId() != ElementId.InvalidElementId)
                {
                    var vft = _doc.GetElement(v.GetTypeId()) as ViewFamilyType;
                    if (vft != null)
                    {
                        viewTypeName = vft.Name;
                    }
                }

                string? sheetNumber = v.get_Parameter(BuiltInParameter.VIEWER_SHEET_NUMBER)?.AsString();
                string? detailNumber = v.get_Parameter(BuiltInParameter.VIEWER_DETAIL_NUMBER)?.AsString();
                bool isOnSheet = !string.IsNullOrEmpty(sheetNumber) && sheetNumber != "---";

                string? sheetName = null;
                if (isOnSheet && sheetNumber != null && sheetDict.ContainsKey(sheetNumber))
                {
                    sheetName = sheetDict[sheetNumber];
                }

                string dependencyStatus = "None";
                if (v.GetPrimaryViewId() != ElementId.InvalidElementId)
                {
                    dependencyStatus = "Dependent";
                }
                else if (v.GetDependentViewIds().Count > 0)
                {
                    dependencyStatus = "Host";
                }

                string? titleOnSheet = v.LookupParameter("Title on Sheet")?.AsString() ?? v.get_Parameter(BuiltInParameter.VIEW_DESCRIPTION)?.AsString();
                string? viewScale = v.get_Parameter(BuiltInParameter.VIEW_SCALE)?.AsInteger().ToString();
                if (!string.IsNullOrEmpty(viewScale)) viewScale = "1:" + viewScale;
                string viewCategory = v.ViewType.ToString();
                if (viewCategory == "ThreeD") viewCategory = "3D View";
                else if (viewCategory == "EngineeringPlan") viewCategory = "Structural Plan";
                else viewCategory = System.Text.RegularExpressions.Regex.Replace(viewCategory, "(\\B[A-Z])", " $1");

                string? associatedLevel = null;
                if (v is ViewPlan plan)
                {
                    associatedLevel = plan.GenLevel?.Name;
                }

                Views.Add(new ViewItemModel
                {
                    RevitView = v,
                    OriginalName = v.Name,
                    NewName = v.Name,
                    ViewType = viewTypeName,
                    IsOnSheet = isOnSheet,
                    DependencyStatus = dependencyStatus,
                    SheetNumber = sheetNumber,
                    DetailNumber = detailNumber,
                    SheetName = sheetName,
                    TitleOnSheet = titleOnSheet,
                    ViewScale = viewScale,
                    ViewCategory = viewCategory,
                    AssociatedLevel = associatedLevel
                });
            }

            txtStatusCount.Text = $"{Views.Count} views loaded";
        }

        private void BtnApplyPreview_Click(object sender, RoutedEventArgs e)
        {
            string findText = txtFind.Text;
            string replaceText = txtReplace.Text;

            if (string.IsNullOrEmpty(findText)) return;

            foreach (var v in Views)
            {
                if (v.IsSelected && v.OriginalName != null)
                {
                    v.NewName = v.OriginalName.Replace(findText, replaceText);
                    v.Status = "Pending";
                }
                else if (!v.IsSelected)
                {
                    v.NewName = v.OriginalName;
                    v.Status = "None";
                }
            }
        }

        private void BtnAutoRenameSheet_Click(object sender, RoutedEventArgs e)
        {
            var sheetViews = Views.Where(v => v.IsOnSheet).ToList();
            var autoRenameWindow = new AutoRenameWindow(sheetViews);
            autoRenameWindow.Owner = this;
            if (autoRenameWindow.ShowDialog() == true)
            {
                UpdateTrigger++;
            }
        }

        private void BtnExecute_Click(object sender, RoutedEventArgs e)
        {
            var viewsToRename = Views.Where(v => v.IsSelected && v.OriginalName != v.NewName).ToList();

            if (viewsToRename.Count == 0)
            {
                MessageBox.Show("No views selected or no names changed.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show($"Are you sure you want to rename {viewsToRename.Count} views in the project?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            int successCount = 0;

            using (Transaction t = new Transaction(_doc, "Rename Views"))
            {
                t.Start();

                foreach (var v in viewsToRename)
                {
                    try
                    {
                        if (v.RevitView != null)
                        {
                            v.RevitView.Name = v.NewName;
                        }
                        v.OriginalName = v.NewName;
                        v.Status = "Success";
                        successCount++;
                    }
                    catch (Exception ex)
                    {
                        v.Status = "Error: " + ex.Message;
                    }
                }

                t.Commit();
            }

            MessageBox.Show($"Successfully renamed {successCount} views.", "Complete", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        private void ApplyFilters()
        {
            if (dataGridViews?.ItemsSource == null) return;
            System.ComponentModel.ICollectionView view = System.Windows.Data.CollectionViewSource.GetDefaultView(dataGridViews.ItemsSource);
            if (view == null) return;

            string searchText = txtLiveFilter?.Text?.Trim() ?? "";
            int sheetFilterIndex = cmbSheetFilter?.SelectedIndex ?? 0;
            int dependencyFilterIndex = cmbDependencyFilter?.SelectedIndex ?? 0;
            int textFilterType = cmbTextFilterType?.SelectedIndex ?? 2;
            bool showSelectedOnly = chkShowSelectedOnly?.IsChecked == true;

            view.Filter = item =>
            {
                var viewItem = item as ViewItemModel;
                if (viewItem == null) return false;

                if (showSelectedOnly && !viewItem.IsSelected) return false;

                // Sheet Filter
                if (sheetFilterIndex == 1 && !viewItem.IsOnSheet) return false;
                if (sheetFilterIndex == 2 && viewItem.IsOnSheet) return false;

                // Dependency Filter
                if (dependencyFilterIndex == 1 && viewItem.DependencyStatus != "Host") return false;
                if (dependencyFilterIndex == 2 && viewItem.DependencyStatus != "Dependent") return false;
                if (dependencyFilterIndex == 3 && viewItem.DependencyStatus != "None") return false;

                // Text Filter
                if (!string.IsNullOrEmpty(searchText))
                {
                    string orig = viewItem.OriginalName ?? "";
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

        private void TxtLiveFilter_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void CmbTextFilterType_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ChkShowSelectedOnly_Click(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void CmbSheetFilter_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void CmbGroupBy_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (Views == null || Views.Count == 0) return;
            var cvs = System.Windows.Data.CollectionViewSource.GetDefaultView(Views);
            if (cvs == null) return;

            cvs.GroupDescriptions.Clear();
            int index = cmbGroupBy?.SelectedIndex ?? 0;
            if (index == 0) cvs.GroupDescriptions.Add(new System.Windows.Data.PropertyGroupDescription("ViewType"));
            else if (index == 1) cvs.GroupDescriptions.Add(new System.Windows.Data.PropertyGroupDescription("SheetStatus"));
            else if (index == 2) cvs.GroupDescriptions.Add(new System.Windows.Data.PropertyGroupDescription("DependencyStatus"));
            else if (index == 3) cvs.GroupDescriptions.Add(new System.Windows.Data.PropertyGroupDescription("SheetNumber"));
            
            UpdateTrigger++;
        }

        private void CmbDependencyFilter_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void BtnSelectAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var v in Views)
            {
                v.IsSelected = true;
            }
        }

        private void BtnSelectNone_Click(object sender, RoutedEventArgs e)
        {
            foreach (var v in Views)
            {
                v.IsSelected = false;
            }
        }

        private void GroupCheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.CheckBox cb && cb.DataContext is System.Windows.Data.CollectionViewGroup group)
            {
                bool isChecked = cb.IsChecked == true;
                foreach (ViewItemModel item in group.Items)
                {
                    item.IsSelected = isChecked;
                }
            }
        }
    }

    public class GroupCountConverter : System.Windows.Data.IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (values.Length > 0 && values[0] is System.Windows.Data.CollectionViewGroup group)
            {
                int total = group.ItemCount;
                int selected = group.Items.Cast<ViewItemModel>().Count(x => x.IsSelected);
                return $"{group.Name} ({selected}/{total})";
            }
            return "";
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class GroupIsCheckedConverter : System.Windows.Data.IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (values.Length > 0 && values[0] is System.Windows.Data.CollectionViewGroup group)
            {
                int total = group.ItemCount;
                int selected = group.Items.Cast<ViewItemModel>().Count(x => x.IsSelected);
                if (selected == total) return true;
                if (selected == 0) return false;
                return DependencyProperty.UnsetValue;
            }
            return false;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
