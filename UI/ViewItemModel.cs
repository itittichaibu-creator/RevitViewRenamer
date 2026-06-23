using System;
using System.ComponentModel;

namespace RevitViewRenamer_R24.UI
{
    public class ViewItemModel : INotifyPropertyChanged
    {
        public static event EventHandler? SelectionChanged;

        private bool _isSelected = true;
        public bool IsSelected
        {
            get { return _isSelected; }
            set 
            { 
                if (_isSelected != value) 
                {
                    _isSelected = value; 
                    OnPropertyChanged(nameof(IsSelected)); 
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        private string? _originalName;
        public string? OriginalName
        {
            get { return _originalName; }
            set
            {
                _originalName = value;
                OnPropertyChanged(nameof(OriginalName));
                OnPropertyChanged(nameof(IsNameChanged));
            }
        }

        private string? _newName;
        public string? NewName
        {
            get { return _newName; }
            set 
            { 
                _newName = value; 
                OnPropertyChanged(nameof(NewName)); 
                OnPropertyChanged(nameof(IsNameChanged));
            }
        }

        public bool IsNameChanged => OriginalName != NewName && OriginalName != null && NewName != null;

        private string _status = "Pending";
        public string Status
        {
            get { return _status; }
            set { _status = value; OnPropertyChanged(nameof(Status)); }
        }

        public Autodesk.Revit.DB.View? RevitView { get; set; }
        public string? ViewType { get; set; }

        public bool IsOnSheet { get; set; }
        public string SheetStatus => IsOnSheet ? "Yes" : "No";

        public string? DependencyStatus { get; set; }

        public string? SheetNumber { get; set; }
        public string? SheetName { get; set; }
        public string? DetailNumber { get; set; }

        public string? TitleOnSheet { get; set; }
        public string? ViewScale { get; set; }
        public string? ReferencingSheet { get; set; }
        public string? ReferencingDetail { get; set; }
        public string? ViewCategory { get; set; }
        public string? AssociatedLevel { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
