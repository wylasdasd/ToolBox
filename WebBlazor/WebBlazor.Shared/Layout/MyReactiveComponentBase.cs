using ReactiveUI.Blazor;
using Rougamo;
using System.ComponentModel;

namespace WebBlazor.Shared.Layout
{
    public interface IAopCatchEx : IRougamo<AopCatchExAttribute>
    { }

    public class MyReactiveComponentBase<T> : ReactiveComponentBase<T>, IAopCatchEx where T : class, INotifyPropertyChanged
    {
        public MyReactiveComponentBase()
        {
        }

        private bool _IsLoading = true;

        public bool IsLoading
        {
            get => _IsLoading;
            set { _IsLoading = value; OnPropertyChanged(); }
        }
    }
}