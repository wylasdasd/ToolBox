using Blazing.Mvvm.ComponentModel;
using CommonHelp;

namespace ToolBox.Components.Pages;

public sealed class UuidGeneratorVM : ViewModelBase
{
    private int _count = 10;
    public int Count
    {
        get => _count;
        set => SetProperty(ref _count, value);
    }

    private bool _includeHyphens = true;
    public bool IncludeHyphens
    {
        get => _includeHyphens;
        set => SetProperty(ref _includeHyphens, value);
    }

    private bool _upperCase;
    public bool UpperCase
    {
        get => _upperCase;
        set => SetProperty(ref _upperCase, value);
    }

    private string _generatedUuids = string.Empty;
    public string GeneratedUuids
    {
        get => _generatedUuids;
        set => SetProperty(ref _generatedUuids, value);
    }

    private string? _errorMessage;
    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public void GenerateUuids()
    {
        ErrorMessage = null;
        var result = RandomHelp.GenerateUuids(Count, IncludeHyphens, UpperCase);
        if (!result.IsSuccess)
        {
            GeneratedUuids = string.Empty;
            ErrorMessage = result.Error;
            return;
        }

        GeneratedUuids = result.Value?.Output ?? string.Empty;
    }

    public void Clear()
    {
        GeneratedUuids = string.Empty;
        ErrorMessage = null;
    }
}
