using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
namespace Demo.WebAPI.Filters;
public sealed class ValidationFilter:IActionFilter {
 public void OnActionExecuting(ActionExecutingContext c){if(!c.ModelState.IsValid)c.Result=new BadRequestObjectResult(c.ModelState);}
 public void OnActionExecuted(ActionExecutedContext c){}
}
