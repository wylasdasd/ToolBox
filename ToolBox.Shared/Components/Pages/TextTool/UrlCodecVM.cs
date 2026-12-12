using Blazing.Mvvm.ComponentModel;
using CommonHelp;
using Microsoft.AspNetCore.Components.Web;

namespace ToolBox.Components.Pages.TextTool;

public sealed class UrlCodecVM : ViewModelBase
{
    private string _plainText = string.Empty;
    private string _encodedText = string.Empty;
    private string? _errorMessage;
    private bool _useEscapeDataString;

    public string PlainText
    {
        get => _plainText;
        set => SetProperty(ref _plainText, value);
    }

    public string EncodedText
    {
        get => _encodedText;
        set => SetProperty(ref _encodedText, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public bool UseEscapeDataString
    {
        get => _useEscapeDataString;
        set => SetProperty(ref _useEscapeDataString, value);
    }

    public void Encode()
    {
        ErrorMessage = null;
        var result = UrlCodecHelp.Encode(PlainText, UseEscapeDataString);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error;
            return;
        }

        EncodedText = result.Value!;
    }

    public void HandlePlainTextKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Enter" && (args.CtrlKey || args.MetaKey))
            Encode();
    }

    public void HandleEncodedTextKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Enter" && (args.CtrlKey || args.MetaKey))
            Decode();
    }

    public void Decode()
    {
        ErrorMessage = null;
        var result = UrlCodecHelp.Decode(EncodedText, UseEscapeDataString);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error;
            return;
        }

        PlainText = result.Value!;
    }

    public void Clear()
    {
        PlainText = string.Empty;
        EncodedText = string.Empty;
        ErrorMessage = null;
    }
}
