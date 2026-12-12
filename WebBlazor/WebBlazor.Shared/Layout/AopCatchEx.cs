using Rougamo;
using Rougamo.Context;
using Serilog;

public class AopCatchExAttribute : MoAttribute
{
    public override void OnEntry(MethodContext context)
    {
    }

    public override void OnException(MethodContext context)
    {
        Log.Information(context.Exception, "Aop捕获异常");
        //throw context.Exception; // 重新抛出异常
    }

    public override void OnSuccess(MethodContext context)
    {
    }

    public override void OnExit(MethodContext context)
    {
    }
}