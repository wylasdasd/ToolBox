using BLL.BLLModels;
using ReactiveUI;
using ViewModel.CoreViewModels;

namespace ViewModel.BussinesViewModels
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