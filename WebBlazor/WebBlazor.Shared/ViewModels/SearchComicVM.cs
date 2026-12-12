using WebBlazor.Shared.Models;
using ReactiveUI;
using WebBlazor.Shared.ViewModels;

namespace WebBlazor.Shared.ViewModels
{
    public class SearchComicViewModel : BaseViewModel
    {
        private string _searchText;

        public string SearchText
        {
            get => _searchText;
            set => this.RaiseAndSetIfChanged(ref _searchText, value);
        }

        public List<MangaData>? MangaDatas { get; set; }

        /// <summary>当前是否为收藏列表视图（Singleton 保留，避免返回搜索页时被 OnInitialized 覆盖）</summary>
        public bool IsCollectView { get; set; }

        public int PageCount { get; set; } = 1;

        public int CurrentIndex { get; set; } = 1;

        public SearchComicViewModel()
        {
        }

        public void SearchComics()
        {
        }
    }

    public class LayoutVM : BaseViewModel
    {
        public LayoutVM()
        {
        }

        private UserBS _UserBS;

        public UserBS UserBS
        {
            get => _UserBS;
            set => this.RaiseAndSetIfChanged(ref _UserBS, value);
        }
    }
}