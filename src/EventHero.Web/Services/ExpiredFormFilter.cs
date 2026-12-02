using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Core.Infrastructure;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace EventHero.Web.Services;

// Every form has a hidden anti-forgery code (protection against fake forms from other sites).
// If a page was opened before the website restarted, its code is old and the form is refused with an empty 400 page.
// Instead, we send the user back to the same page with a clear message: "please try again".
public class ExpiredFormFilter : IAlwaysRunResultFilter
{
    private readonly ITempDataDictionaryFactory _tempData;

    public ExpiredFormFilter(ITempDataDictionaryFactory tempData) => _tempData = tempData;

    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not IAntiforgeryValidationFailedResult) return;

        var temp = _tempData.GetTempData(context.HttpContext);
        temp["FlashMessage"] = "This page was open for too long. Please try again.";
        temp["FlashOk"] = false;

        var request = context.HttpContext.Request;
        context.Result = new RedirectResult(request.PathBase + request.Path + request.QueryString);
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}
