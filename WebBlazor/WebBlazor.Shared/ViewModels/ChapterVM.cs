using WebBlazor.Shared.Models;
using ReactiveUI;
using WebBlazor.Shared.ViewModels;

namespace WebBlazor.Shared.ViewModels
{
    public class DisplayChapterVM : BaseViewModel
    {
        private List<ChapterData> _Chapters;

        public List<ChapterData> Chapters
        {
            get => _Chapters;
            set => this.RaiseAndSetIfChanged(ref _Chapters, value);
        }

        public MangaData? MangaData { get; set; }
    }
}