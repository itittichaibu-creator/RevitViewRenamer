using System;
using System.ComponentModel;

namespace RevitViewRenamer_R24.UI
{
    public class ViewItemModel : INotifyPropertyChanged
    {
        private bool _isSelected = true;
        public bool IsSelected
        {
            get { return _isSelected; }
            set { _isSelected = value; OnPropertyChanged(nameof(IsSelected)); }
        }

        public string? OriginalName { get; set; }

        private string? _newName;
        public string? NewName
        {
            get { return _newName; }
            set { _newName = value; OnPropertyChanged(nameof(NewName)); }
        }

        private string _status = "Pending";
        public string Status
        {
            get { return _status; }
            set { _status = value; OnPropertyChanged(nameof(Status)); }
        }

        public Autodesk.Revit.DB.View? RevitView { get; set; }
        public string? ViewType { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
