namespace Demo.WebAPI.Middlewares;
public sealed class RequestIdMiddleware(RequestDelegate next) {
 public async Task InvokeAsync(HttpContext context){
 context.Response.Headers["X-Request-Id"]=context.TraceIdentifier;
 await next(context);
 }
}
