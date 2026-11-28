using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BallastLane.Api.Errors;

public static class ValidationProblems
{
    public static ValidationProblemDetails Create(HttpContext context, IDictionary<string, string[]> errors,
        int statusCode = StatusCodes.Status400BadRequest)
    {
        var modelState = new ModelStateDictionary();
        foreach (var (field, messages) in errors)
            foreach (var message in messages)
                modelState.AddModelError(field, message);
        return context.RequestServices.GetRequiredService<ProblemDetailsFactory>()
            .CreateValidationProblemDetails(context, modelState, statusCode: statusCode);
    }

    public static IActionResult FromModelState(ActionContext context)
    {
        var errors = new Dictionary<string, List<string>>();
        foreach (var (key, entry) in context.ModelState)
        {
            if (entry is null || entry.Errors.Count == 0) continue;
            var field = NormalizeKey(key);
            if (!errors.TryGetValue(field, out var messages))
                errors[field] = messages = [];
            foreach (var error in entry.Errors)
                messages.Add(error.Exception is not null || string.IsNullOrWhiteSpace(error.ErrorMessage)
                    ? InvalidValueMessage(field) : error.ErrorMessage);
        }
        var problem = Create(context.HttpContext,
            errors.ToDictionary(pair => pair.Key, pair => pair.Value.Distinct().ToArray()));
        var response = new BadRequestObjectResult(problem);
        response.ContentTypes.Add("application/problem+json");
        return response;
    }

    private static string NormalizeKey(string key)
    {
        if (string.IsNullOrEmpty(key) || key == "$") return "body";
        return JsonNamingPolicy.CamelCase.ConvertName(key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key);
    }

    private static string InvalidValueMessage(string field) => field switch
    {
        "dueDate" => "Due date must be a date in yyyy-MM-dd format.",
        "status" => "Status must be ToDo, InProgress, or Done.",
        "body" => "A valid JSON request body is required.",
        _ => "The supplied value is invalid."
    };
}
