using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using System.Net;
using Tools.Framework.Exceptions;

namespace WebBlazor.Exceptions
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            var problemDetails = new ProblemDetails
            {
                Title = "发生了一个错误",
                Status = (int)HttpStatusCode.InternalServerError,
                Detail = "发生了一个意外错误，请稍后重试。",
                Instance = httpContext.Request.Path
            };

            if (exception is NotFoundDataException)
            {
                problemDetails.Status = (int)HttpStatusCode.NoContent;
            }
            if (exception is DBException)
            {
                problemDetails.Status = (int)HttpStatusCode.InternalServerError;
            }
            else
            {
                // 记录异常日志，非常重要，用于监控和调试
                Log.Error(exception, "发生异常: {ErrorMessage}", exception.Message);

                // 在开发环境中，您可能希望包含更多详细信息
                if (httpContext.RequestServices.GetService<IWebHostEnvironment>()?.IsDevelopment() == true)
                {
                    problemDetails.Detail = exception.Message;
                    problemDetails.Extensions.Add("traceId", httpContext.TraceIdentifier);
                    problemDetails.Extensions.Add("stackTrace", exception.StackTrace);
                }
            }

            // 设置响应状态码和内容类型
            httpContext.Response.StatusCode = problemDetails.Status.Value;
            httpContext.Response.ContentType = "application/problem+json";

            // 将 ProblemDetails 对象作为 JSON 响应写入
            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

            // 返回 true 表示异常已被处理，后续的异常处理器不应再处理它。
            return true;
        }
    }
}