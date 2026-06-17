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

        public RenamerWindow(Document doc)
        {
            InitializeComponent();
            _doc = doc;
            dataGridViews.ItemsSource = Views;
            LoadViews();
        }

        private void LoadViews()
        {
            Views.Clear();
            
            // Get all views loaded in the document that are not templates
            FilteredElementCollector collector = new FilteredElementCollector(_doc);
            collector.OfClass(typeof(View));

            var viewList = collector.Cast<View>().Where(v => !v.IsTemplate).OrderBy(v => v.Name).ToList();

            foreach (var v in viewList)
            {
                Views.Add(new ViewItemModel
                {
                    RevitView = v,
                    OriginalName = v.Name,
                    NewName = v.Name,
                    ViewType = v.ViewType.ToString()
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
        private void TxtLiveFilter_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (dataGridViews.ItemsSource == null) return;
            System.ComponentModel.ICollectionView view = System.Windows.Data.CollectionViewSource.GetDefaultView(dataGridViews.ItemsSource);
            if (view == null) return;

            string searchText = txtLiveFilter.Text.Trim();

            if (string.IsNullOrEmpty(searchText))
            {
                view.Filter = null;
            }
            else
            {
                try
                {
                    // Allow normal text to match as wildcard (e.g. "door" -> "*door*")
                    string wildcard = searchText;
                    if (!wildcard.Contains("*") && !wildcard.Contains("?"))
                    {
                        wildcard = "*" + wildcard + "*";
                    }

                    string regexPattern = "^" + System.Text.RegularExpressions.Regex.Escape(wildcard).Replace("\\*", ".*").Replace("\\?", ".") + "$";
                    var regex = new System.Text.RegularExpressions.Regex(regexPattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                    view.Filter = item =>
                    {
                        var viewItem = item as ViewItemModel;
                        if (viewItem == null) return false;
                        return regex.IsMatch(viewItem.OriginalName) || regex.IsMatch(viewItem.NewName);
                    };
                }
                catch
                {
                    // Ignore regex syntax errors during typing
                }
            }
        }
    }
}
