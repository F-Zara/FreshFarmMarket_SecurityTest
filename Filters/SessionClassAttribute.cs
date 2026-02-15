using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using FreshFarmMarket.Models; // Update with your namespace

public class SessionCheckAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var httpContext = context.HttpContext;
        var userEmail = httpContext.Session.GetString("UserEmail");
        var currentSessionId = httpContext.Session.Id;

        // If user is not logged in, skip check
        if (string.IsNullOrEmpty(userEmail)) return;

        // Get Database Service manually (since filters aren't injected normally)
        var dbContext = httpContext.RequestServices.GetService<AuthDbContext>();

        var user = dbContext.Users.FirstOrDefault(u => u.Email == userEmail);

        // If Session IDs don't match, force logout
        if (user != null && user.CurrentSessionId != currentSessionId)
        {
            httpContext.Session.Clear();

            // Redirect to Login with a warning
            var controller = (Controller)context.Controller;
            controller.TempData["ErrorMessage"] = "You have been logged out because your account was accessed from another device.";

            context.Result = new RedirectToActionResult("Login", "Account", null);
        }
    }
}