using BookNest.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookNest.Controllers;

/// <summary>Shared helpers for controllers that show a one-time success or error message.</summary>
public abstract class AppController : Controller
{
    protected void Flash(LendingResult result)
    {
        if (result.Success) TempData["Success"] = result.Message;
        else TempData["Error"] = result.Message;
    }
}
