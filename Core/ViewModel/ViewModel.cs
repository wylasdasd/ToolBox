using ReactiveUI;
using System.Reactive;
using System.Reactive.Linq;
using ViewModel.CoreViewModels;

namespace ViewModel
{
    public class CounterViewModel : BaseViewModel
    {
        private int _currentCount;

        private readonly ObservableAsPropertyHelper<int> _count;

        public CounterViewModel()
        {
            Increment = ReactiveCommand.CreateFromTask(IncrementCount);
            _count = Increment.ToProperty(this, x => x.CurrentCount, scheduler: RxApp.MainThreadScheduler);
        }

        public int CurrentCount => _count.Value;

        private string _name = "bbb";

        public string Name
        {
            get => _name;
            set => this.RaiseAndSetIfChanged(ref _name, value);
        }

        public ReactiveCommand<Unit, int> Increment { get; }

        private Task<int> IncrementCount()
        {
            _currentCount++;
            Name = "asdasd";
            return Task.FromResult(_currentCount);
        }
    }

    public class GreetingViewModel : BaseViewModel
    {
        private string _name;

        private readonly ObservableAsPropertyHelper<bool> _canClear;
        private readonly ObservableAsPropertyHelper<string> _greeting;

        public ReactiveCommand<Unit, Unit> Clear { get; }

        public bool CanClear => _canClear.Value;

        public string Greeting => _greeting.Value;

        public string Name
        {
            get => _name;
            set => this.RaiseAndSetIfChanged(ref _name, value);
        }

        public GreetingViewModel()
        {
            var canClear = this.WhenAnyValue(x => x.Name)
                .Select(name => !string.IsNullOrEmpty(name));

            Clear = ReactiveCommand.Create(
                () => { Name = string.Empty; },
                canClear);

            _canClear = Clear.CanExecute
                .ToProperty(this, x => x.CanClear);

            _greeting = this.WhenAnyValue(x => x.Name)
                .Select(x => string.IsNullOrWhiteSpace(x) ? string.Empty : $"Hello, {x}!")
                .ToProperty(this, x => x.Greeting);
        }
    }
}