using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace BlazorHelps.Layout
{
    public class MyComponentBase : ComponentBase, IAopCatchEx
    {
        public MyComponentBase() : base()
        {
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            MyBuildRenderTree(builder);
        }

        protected virtual void MyBuildRenderTree(RenderTreeBuilder builder)
        {
        }

        protected override void OnInitialized()
        {
        }

        protected override Task OnInitializedAsync()
        {
            return Task.CompletedTask;
        }

        protected override void OnParametersSet()
        {
        }

        protected override Task OnParametersSetAsync()
        {
            return Task.CompletedTask;
        }

        protected override bool ShouldRender()
        {
            return true;
        }

        protected override void OnAfterRender(bool firstRender)
        {
        }

        protected override Task OnAfterRenderAsync(bool firstRender)
        {
            return Task.CompletedTask;
        }
    }
}