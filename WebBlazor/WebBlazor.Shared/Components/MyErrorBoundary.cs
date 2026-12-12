using Microsoft.AspNetCore.Components.Web;
using Serilog;

namespace WebBlazor.Shared.Components
{
    public class MyErrorBoundary : ErrorBoundary
    {
        public new Exception? CurrentException => base.CurrentException;

        protected override Task OnErrorAsync(Exception ex)
        {
            Log.Error(ex, "发生异常");
            return Task.CompletedTask;
        }
    }
}
